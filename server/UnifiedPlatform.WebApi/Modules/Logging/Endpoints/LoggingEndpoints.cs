using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Logging.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Logging
{
    public static class LoggingEndpoints
    {
        private static readonly HashSet<string> AllowedCategories = ["http", "runtime", "chunk-load"];
        private static readonly HashSet<string> AllowedLevels = ["error", "warn", "info", "debug"];
        private const string AppInsightsConnectionStringMissingErrorCode = "ClientTelemetry.AppInsightsConnectionStringMissing";
        private const string AppInsightsConnectionStringMissingAlertCacheKey = "TelemetryAlerts:ClientTelemetry.AppInsightsConnectionStringMissing";
        private const string AppInsightsConnectionStringMissingAlertCooldownConfigKey = "TelemetryAlerts:AppInsightsConnectionStringMissingAlertCooldownSeconds";
        private static readonly TimeSpan AppInsightsConnectionStringMissingAlertCooldown = TimeSpan.FromHours(12);
        private const string BreakingErrorDailyDigestCacheKey = "TelemetryAlerts:BreakingErrors:DailyDigest";
        private const string BreakingErrorImmediateAlertCachePrefix = "TelemetryAlerts:BreakingErrors:Immediate:";
        private const string BreakingErrorDailyDigestIntervalConfigKey = "TelemetryAlerts:BreakingDailyDigestIntervalSeconds";
        private const string BreakingErrorImmediateAlertCooldownConfigKey = "TelemetryAlerts:BreakingImmediateAlertCooldownSeconds";
        private const string AnonymousRateLimitWindowSecondsConfigKey = "TelemetryAlerts:AnonymousRateLimitWindowSeconds";
        private const string AnonymousRateLimitMaxRequestsConfigKey = "TelemetryAlerts:AnonymousRateLimitMaxRequests";
        private const string AnonymousRateLimitCacheKeyPrefix = "TelemetryAlerts:AnonymousIngestionRate:";
        private const string AnonymousRateLimitedTelemetryEventName = "ClientLogs.AnonymousRateLimited";
        private const string DefaultAlertRecipient = "portal@atwell.com";
        private const string EnableEmailsInDevelopmentConfigKey = "TelemetryAlerts:EnableEmailsInDevelopment";
        private const string TelemetryHarnessSource = "telemetry-dev-harness";
        private const string TelemetryHarnessUsername = "Telemetry Test";
        private static readonly TimeSpan BreakingErrorDailyDigestInterval = TimeSpan.FromDays(1);
        private static readonly TimeSpan BreakingErrorImmediateAlertCooldown = TimeSpan.FromSeconds(60);
        private static readonly TimeSpan AnonymousRateLimitWindow = TimeSpan.FromSeconds(60);
        private static readonly SemaphoreSlim BreakingErrorDailyDigestSemaphore = new(1, 1);
        private const int AnonymousRateLimitMaxRequests = 120;
        private const long MaxUnixTimeMilliseconds = 253402300799999;

        public static void AddLoggingEndpoints(this WebApplication app, IModule module)
        {
            app.MapPost(module.RootPath, CreateLogAsync).AllowAnonymous();
        }

        public static async Task<IResult> CreateLogAsync(
            [FromBody] CreateBreakingClientLogRequest? request,
            ILoggingService loggingService,
            IApplicationInsightsService applicationInsightsService,
            IEmailService emailService,
            IMemoryCache memoryCache,
            IConfiguration configuration,
            ILogger<Module> logger,
            HttpContext context,
            IWebHostEnvironment? hostEnvironment = null)
        {
            if (ShouldThrottleAnonymousRequest(context, request, memoryCache, configuration, out var retryAfterSeconds))
            {
                context.Response.Headers.RetryAfter = retryAfterSeconds.ToString();
                await TrackTelemetryHealthSafeAsync(
                    applicationInsightsService,
                    AnonymousRateLimitedTelemetryEventName,
                    new Dictionary<string, string>
                    {
                        ["endpoint"] = "/logs",
                        ["category"] = request?.Data?.Category?.Trim() ?? string.Empty,
                        ["source"] = request?.Data?.Source?.Trim() ?? string.Empty,
                        ["traceId"] = request?.Data?.TraceId?.Trim() ?? string.Empty
                    });
                return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            }

            var errors = ValidateRequest(request);
            if (errors.Count > 0)
            {
                await TrackTelemetryHealthSafeAsync(
                    applicationInsightsService,
                    "ClientLogs.ValidationFailed",
                    new Dictionary<string, string>
                    {
                        ["endpoint"] = "/logs",
                        ["errorCount"] = errors.Count.ToString(),
                        ["level"] = request?.Level?.Trim() ?? string.Empty,
                        ["category"] = request?.Data?.Category?.Trim() ?? string.Empty,
                        ["source"] = request?.Data?.Source?.Trim() ?? string.Empty,
                        ["traceId"] = request?.Data?.TraceId?.Trim() ?? string.Empty
                    });

                logger.LogWarning(
                    "Skipping invalid breaking client log payload. Validation keys: {ValidationKeys}",
                    string.Join(",", errors.Keys.OrderBy(key => key, StringComparer.Ordinal)));
                return Results.Ok();
            }

            var isDevelopment = hostEnvironment?.IsDevelopment() == true;
            var username = ResolveUsername(context, request!, isDevelopment);
            var source = context.Request.Headers.Referer.ToString();
            var timestampUtc = request!.Data!.TimestampUtc!.Value;

            var log = new ClientLogViewModel
            {
                Level = request.Level!.Trim(),
                Message = request.Message!.Trim(),
                Data = request.Data,
                Username = username,
                Source = source,
                Timestamp = DateTimeOffset.FromUnixTimeMilliseconds(timestampUtc).UtcDateTime
            };

            try
            {
                await loggingService.Log(log);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to persist breaking client log payload.");
                await TrackTelemetryHealthSafeAsync(
                    applicationInsightsService,
                    "ClientLogs.PersistenceFailed",
                    new Dictionary<string, string>
                    {
                        ["endpoint"] = "/logs",
                        ["category"] = request.Data.Category?.Trim() ?? string.Empty,
                        ["source"] = request.Data.Source?.Trim() ?? string.Empty,
                        ["traceId"] = request.Data.TraceId?.Trim() ?? string.Empty,
                        ["requestId"] = request.Data.RequestId?.Trim() ?? string.Empty,
                        ["sessionId"] = request.Data.SessionId?.Trim() ?? string.Empty
                    });
            }

            if (hostEnvironment?.IsDevelopment() == true && !ShouldSendEmailsInDevelopment(configuration))
            {
                return Results.Ok();
            }

            await SendAppInsightsConnectionStringMissingAlertEmailAsync(
                request,
                emailService,
                memoryCache,
                configuration,
                logger);

            await ProcessBreakingErrorAlertEmailsAsync(
                request,
                emailService,
                memoryCache,
                configuration,
                logger);

            return Results.Ok();
        }

        private static Dictionary<string, string[]> ValidateRequest(CreateBreakingClientLogRequest? request)
        {
            var errors = new Dictionary<string, string[]>();
            if (request == null)
            {
                AddError(errors, "request", "Request payload is required.");
                return errors;
            }

            ValidateRequiredField(errors, request.Level, "level", "Level is required.");
            if (!string.IsNullOrWhiteSpace(request.Level) && !AllowedLevels.Contains(request.Level.Trim().ToLowerInvariant()))
            {
                AddError(errors, "level", "Level must be one of: error, warn, info, debug.");
            }

            ValidateRequiredField(errors, request.Message, "message", "Message is required.");

            if (request.Data == null)
            {
                AddError(errors, "data", "Data is required.");
                return errors;
            }

            if (request.Data.IsBreaking != true)
            {
                AddError(errors, "data.isBreaking", "isBreaking must be true for /logs payloads.");
            }

            ValidateRequiredField(errors, request.Data.Category, "data.category", "Category is required.");
            if (!string.IsNullOrWhiteSpace(request.Data.Category)
                && !AllowedCategories.Contains(request.Data.Category.Trim().ToLowerInvariant()))
            {
                AddError(errors, "data.category", "Category must be one of: http, runtime, chunk-load.");
            }

            ValidateRequiredField(errors, request.Data.SessionId, "data.sessionId", "SessionId is required.");
            ValidateRequiredField(errors, request.Data.Source, "data.source", "Source is required.");
            ValidateRequiredField(errors, request.Data.TraceId, "data.traceId", "TraceId is required.");

            if (!request.Data.TimestampUtc.HasValue || request.Data.TimestampUtc.Value <= 0)
            {
                AddError(errors, "data.timestampUtc", "TimestampUtc must be a UnixTimeMilliseconds value greater than 0.");
            }
            else if (request.Data.TimestampUtc.Value > MaxUnixTimeMilliseconds)
            {
                AddError(errors, "data.timestampUtc", "TimestampUtc exceeds supported UnixTimeMilliseconds range.");
            }

            if (request.Data.SuppressedDuplicateCount.HasValue && request.Data.SuppressedDuplicateCount.Value < 0)
            {
                AddError(errors, "data.suppressedDuplicateCount", "SuppressedDuplicateCount cannot be negative.");
            }

            if (request.Data.Status.HasValue && (request.Data.Status.Value < 0 || request.Data.Status.Value > 999))
            {
                AddError(errors, "data.status", "Status must be between 0 and 999.");
            }

            if (request.Data.Breadcrumbs != null && request.Data.Breadcrumbs.Count > 20)
            {
                AddError(errors, "data.breadcrumbs", "Breadcrumbs cannot contain more than 20 entries.");
            }

            return errors;
        }

        private static void ValidateRequiredField(
            Dictionary<string, string[]> errors,
            string? value,
            string key,
            string message)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                AddError(errors, key, message);
            }
        }

        private static void AddError(Dictionary<string, string[]> errors, string key, string message)
        {
            if (errors.TryGetValue(key, out var existing))
            {
                errors[key] = [.. existing, message];
                return;
            }

            errors[key] = [message];
        }

        private static async Task TrackTelemetryHealthSafeAsync(
            IApplicationInsightsService applicationInsightsService,
            string eventName,
            IReadOnlyDictionary<string, string> properties)
        {
            try
            {
                await applicationInsightsService.TrackTelemetryHealthAsync(eventName, properties);
            }
            catch
            {
            }
        }

        private static async Task SendAppInsightsConnectionStringMissingAlertEmailAsync(
            CreateBreakingClientLogRequest request,
            IEmailService emailService,
            IMemoryCache memoryCache,
            IConfiguration configuration,
            ILogger<Module> logger)
        {
            if (!string.Equals(
                request.Data?.ErrorCode?.Trim(),
                AppInsightsConnectionStringMissingErrorCode,
                StringComparison.Ordinal))
            {
                return;
            }

            if (memoryCache.TryGetValue(AppInsightsConnectionStringMissingAlertCacheKey, out _))
            {
                return;
            }

            if (!TryGetAlertEmailAddresses(configuration, logger, out var sender, out var recipient))
            {
                return;
            }

            var timestampUtc = request.Data?.TimestampUtc ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var occurredUtc = DateTimeOffset.FromUnixTimeMilliseconds(timestampUtc).UtcDateTime;
            var subject = "Portal Alert: Frontend App Insights Not Initialized";
            var body = string.Join(Environment.NewLine,
            [
                "The variable applicationInsightsConnectionString was not provided during frontend build. Application Insights has not been initialized.",
                string.Empty,
                $"OccurredUtc: {occurredUtc:O}",
                $"Environment: {request.Data?.EnvironmentName ?? "unknown"}",
                $"Route: {request.Data?.NormalizedRoute ?? "unknown"}",
                $"Operation: {request.Data?.OperationName ?? "unknown"}",
                $"Feature: {request.Data?.Feature ?? "unknown"}",
                $"TraceId: {request.Data?.TraceId ?? "unknown"}",
                $"SessionId: {request.Data?.SessionId ?? "unknown"}",
                $"Source: {request.Data?.Source ?? "unknown"}",
                $"Message: {request.Message ?? "unknown"}"
            ]);

            try
            {
                var cooldown = GetConfiguredInterval(
                    configuration,
                    AppInsightsConnectionStringMissingAlertCooldownConfigKey,
                    AppInsightsConnectionStringMissingAlertCooldown);
                await emailService.SendEmailAsync(
                    sender,
                    subject,
                    body,
                    [recipient],
                    isHtml: false);
                memoryCache.Set(
                    AppInsightsConnectionStringMissingAlertCacheKey,
                    true,
                    cooldown);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send App Insights missing-key alert email.");
            }
        }

        private static async Task ProcessBreakingErrorAlertEmailsAsync(
            CreateBreakingClientLogRequest request,
            IEmailService emailService,
            IMemoryCache memoryCache,
            IConfiguration configuration,
            ILogger<Module> logger)
        {
            if (!TryGetAlertEmailAddresses(configuration, logger, out var sender, out var recipient))
            {
                return;
            }

            if (string.Equals(
                request.Data?.ErrorCode?.Trim(),
                AppInsightsConnectionStringMissingErrorCode,
                StringComparison.Ordinal))
            {
                return;
            }

            var statusCode = ResolveStatusCode(request.Data);
            var immediateAlertCooldown = GetConfiguredInterval(
                configuration,
                BreakingErrorImmediateAlertCooldownConfigKey,
                BreakingErrorImmediateAlertCooldown);
            var dailyDigestInterval = GetConfiguredInterval(
                configuration,
                BreakingErrorDailyDigestIntervalConfigKey,
                BreakingErrorDailyDigestInterval);
            if (statusCode is >= 500)
            {
                await SendImmediateBreakingErrorAlertEmailAsync(
                    request,
                    statusCode.Value,
                    sender,
                    recipient,
                    immediateAlertCooldown,
                    emailService,
                    memoryCache,
                    logger);
                return;
            }

            await UpsertDailyBreakingErrorDigestAsync(
                request,
                sender,
                recipient,
                dailyDigestInterval,
                emailService,
                memoryCache,
                logger);
        }

        private static bool TryGetAlertEmailAddresses(
            IConfiguration configuration,
            ILogger<Module> logger,
            out string sender,
            out string recipient)
        {
            sender = configuration["Notifications:SystemSenderEmail"]?.Trim() ?? string.Empty;
            recipient = DefaultAlertRecipient;
            if (string.IsNullOrWhiteSpace(sender))
            {
                logger.LogWarning(
                    "Skipping telemetry alert email because Notifications:SystemSenderEmail is not configured.");
                return false;
            }

            return true;
        }

        private static int? ResolveStatusCode(BreakingClientLogDataRequest? data)
        {
            if (data?.Status is >= 0)
            {
                return data.Status.Value;
            }

            if (int.TryParse(data?.ErrorCode?.Trim(), out var parsedStatusCode))
            {
                return parsedStatusCode;
            }

            return null;
        }

        private static async Task SendImmediateBreakingErrorAlertEmailAsync(
            CreateBreakingClientLogRequest request,
            int statusCode,
            string sender,
            string recipient,
            TimeSpan immediateAlertCooldown,
            IEmailService emailService,
            IMemoryCache memoryCache,
            ILogger<Module> logger)
        {
            var alertKey = string.Join(
                "|",
                statusCode,
                request.Data?.Category?.Trim() ?? string.Empty,
                request.Data?.Source?.Trim() ?? string.Empty,
                request.Data?.NormalizedRoute?.Trim() ?? string.Empty,
                request.Data?.OperationName?.Trim() ?? string.Empty,
                request.Data?.ErrorCode?.Trim() ?? string.Empty);
            var cacheKey = $"{BreakingErrorImmediateAlertCachePrefix}{alertKey}";
            if (memoryCache.TryGetValue(cacheKey, out _))
            {
                return;
            }

            var timestampUtc = request.Data?.TimestampUtc ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var occurredUtc = DateTimeOffset.FromUnixTimeMilliseconds(timestampUtc).UtcDateTime;
            var subject = $"Unified Platform Alert: Breaking Error {statusCode}";
            var body = string.Join(Environment.NewLine,
            [
                "A breaking client error with status code >= 500 was recorded.",
                string.Empty,
                $"OccurredUtc: {occurredUtc:O}",
                $"StatusCode: {statusCode}",
                $"Category: {request.Data?.Category ?? "unknown"}",
                $"Environment: {request.Data?.EnvironmentName ?? "unknown"}",
                $"Route: {request.Data?.NormalizedRoute ?? "unknown"}",
                $"Operation: {request.Data?.OperationName ?? "unknown"}",
                $"Feature: {request.Data?.Feature ?? "unknown"}",
                $"ErrorCode: {request.Data?.ErrorCode ?? "unknown"}",
                $"TraceId: {request.Data?.TraceId ?? "unknown"}",
                $"RequestId: {request.Data?.RequestId ?? "unknown"}",
                $"SessionId: {request.Data?.SessionId ?? "unknown"}",
                $"Source: {request.Data?.Source ?? "unknown"}",
                $"Message: {request.Message ?? "unknown"}"
            ]);

            try
            {
                await emailService.SendEmailAsync(
                    sender,
                    subject,
                    body,
                    [recipient],
                    isHtml: false);
                memoryCache.Set(
                    cacheKey,
                    true,
                    immediateAlertCooldown);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to send immediate breaking-error alert email.");
            }
        }

        private static async Task UpsertDailyBreakingErrorDigestAsync(
            CreateBreakingClientLogRequest request,
            string sender,
            string recipient,
            TimeSpan digestInterval,
            IEmailService emailService,
            IMemoryCache memoryCache,
            ILogger<Module> logger)
        {
            await BreakingErrorDailyDigestSemaphore.WaitAsync();
            try
            {
                var now = DateTimeOffset.UtcNow;
                var nowTimestampUtc = now.ToUnixTimeMilliseconds();
                var state = memoryCache.GetOrCreate(
                    BreakingErrorDailyDigestCacheKey,
                    _ => new BreakingErrorDailyDigestState
                    {
                        LastSentTimestampUtc = nowTimestampUtc
                    });
                if (state is null)
                {
                    return;
                }

                var signature = string.Join(
                    "|",
                    request.Data?.Category?.Trim() ?? string.Empty,
                    request.Data?.Source?.Trim() ?? string.Empty,
                    request.Data?.ErrorCode?.Trim() ?? string.Empty,
                    request.Data?.Status?.ToString() ?? string.Empty,
                    request.Data?.NormalizedRoute?.Trim() ?? string.Empty,
                    request.Data?.OperationName?.Trim() ?? string.Empty,
                    request.Message?.Trim() ?? string.Empty);

                if (!state.Entries.TryGetValue(signature, out var entry))
                {
                    entry = new BreakingErrorDigestEntry
                    {
                        Category = request.Data?.Category?.Trim() ?? string.Empty,
                        EnvironmentName = request.Data?.EnvironmentName?.Trim() ?? string.Empty,
                        ErrorCode = request.Data?.ErrorCode?.Trim() ?? string.Empty,
                        Feature = request.Data?.Feature?.Trim() ?? string.Empty,
                        LastMessage = request.Message?.Trim() ?? string.Empty,
                        LastOccurredTimestampUtc = request.Data?.TimestampUtc ?? nowTimestampUtc,
                        LastOperationName = request.Data?.OperationName?.Trim() ?? string.Empty,
                        LastRoute = request.Data?.NormalizedRoute?.Trim() ?? string.Empty,
                        LastSource = request.Data?.Source?.Trim() ?? string.Empty,
                        LastStatusCode = ResolveStatusCode(request.Data),
                        LastTraceId = request.Data?.TraceId?.Trim() ?? string.Empty,
                        OccurrenceCount = 0
                    };
                    state.Entries[signature] = entry;
                }

                entry.OccurrenceCount += 1;
                entry.LastOccurredTimestampUtc = request.Data?.TimestampUtc ?? nowTimestampUtc;
                entry.LastTraceId = request.Data?.TraceId?.Trim() ?? entry.LastTraceId;
                entry.LastMessage = request.Message?.Trim() ?? entry.LastMessage;
                entry.LastSource = request.Data?.Source?.Trim() ?? entry.LastSource;
                entry.LastRoute = request.Data?.NormalizedRoute?.Trim() ?? entry.LastRoute;
                entry.LastOperationName = request.Data?.OperationName?.Trim() ?? entry.LastOperationName;
                entry.LastStatusCode = ResolveStatusCode(request.Data) ?? entry.LastStatusCode;
                entry.ErrorCode = request.Data?.ErrorCode?.Trim() ?? entry.ErrorCode;
                entry.Feature = request.Data?.Feature?.Trim() ?? entry.Feature;
                entry.EnvironmentName = request.Data?.EnvironmentName?.Trim() ?? entry.EnvironmentName;
                entry.Category = request.Data?.Category?.Trim() ?? entry.Category;

                if (nowTimestampUtc - state.LastSentTimestampUtc < digestInterval.TotalMilliseconds)
                {
                    return;
                }

                if (state.Entries.Count == 0)
                {
                    state.LastSentTimestampUtc = nowTimestampUtc;
                    return;
                }

                var reportStartUtc = DateTimeOffset.FromUnixTimeMilliseconds(state.LastSentTimestampUtc).UtcDateTime;
                var reportEndUtc = now.UtcDateTime;
                var topEntries = state.Entries
                    .Values
                    .OrderByDescending(x => x.OccurrenceCount)
                    .ThenByDescending(x => x.LastOccurredTimestampUtc)
                    .Take(25)
                    .ToList();
                var lines = new List<string>
                {
                    "Daily breaking error digest for non-5xx client breaking errors.",
                    string.Empty,
                    $"ReportWindowStartUtc: {reportStartUtc:O}",
                    $"ReportWindowEndUtc: {reportEndUtc:O}",
                    $"UniqueSignatures: {state.Entries.Count}",
                    $"TotalOccurrences: {state.Entries.Values.Sum(x => x.OccurrenceCount)}",
                    string.Empty,
                    "Top Signatures:"
                };

                for (var i = 0; i < topEntries.Count; i++)
                {
                    var digestEntry = topEntries[i];
                    var occurredUtc = DateTimeOffset.FromUnixTimeMilliseconds(digestEntry.LastOccurredTimestampUtc).UtcDateTime;
                    lines.Add(
                        $"{i + 1}. Count={digestEntry.OccurrenceCount} | Category={digestEntry.Category} | Status={digestEntry.LastStatusCode?.ToString() ?? "unknown"} | ErrorCode={digestEntry.ErrorCode} | Source={digestEntry.LastSource} | Route={digestEntry.LastRoute} | Operation={digestEntry.LastOperationName} | Feature={digestEntry.Feature} | Environment={digestEntry.EnvironmentName} | LastOccurredUtc={occurredUtc:O} | TraceId={digestEntry.LastTraceId} | Message={digestEntry.LastMessage}");
                }

                var subject = "Unified Platform Daily Breaking Error Digest";

                try
                {
                    await emailService.SendEmailAsync(
                        sender,
                        subject,
                        string.Join(Environment.NewLine, lines),
                        [recipient],
                        isHtml: false);
                    state.Entries.Clear();
                    state.LastSentTimestampUtc = nowTimestampUtc;
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Failed to send daily breaking-error digest email.");
                }
            }
            finally
            {
                BreakingErrorDailyDigestSemaphore.Release();
            }
        }

        private static bool ShouldSendEmailsInDevelopment(IConfiguration configuration)
        {
            return bool.TryParse(configuration[EnableEmailsInDevelopmentConfigKey], out var enabled) && enabled;
        }

        private static bool ShouldThrottleAnonymousRequest(
            HttpContext context,
            CreateBreakingClientLogRequest? request,
            IMemoryCache memoryCache,
            IConfiguration configuration,
            out int retryAfterSeconds)
        {
            retryAfterSeconds = 0;
            if (context.User.Identity?.IsAuthenticated == true)
            {
                return false;
            }

            var window = GetConfiguredInterval(configuration, AnonymousRateLimitWindowSecondsConfigKey, AnonymousRateLimitWindow);
            var maxRequests = GetConfiguredPositiveInt(configuration, AnonymousRateLimitMaxRequestsConfigKey, AnonymousRateLimitMaxRequests);
            var nowUtc = DateTimeOffset.UtcNow;
            var currentWindow = nowUtc.ToUnixTimeSeconds() / (long)window.TotalSeconds;
            var ipAddress = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var userAgent = context.Request.Headers.UserAgent.ToString().Trim();
            var cacheKey = string.Join(
                "|",
                AnonymousRateLimitCacheKeyPrefix,
                currentWindow.ToString(),
                ipAddress,
                userAgent);
            var counter = memoryCache.GetOrCreate(
                cacheKey,
                entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = window + TimeSpan.FromSeconds(5);
                    return new AnonymousIngestionCounter();
                });
            if (counter is null)
            {
                return false;
            }

            var currentCount = Interlocked.Increment(ref counter.Count);
            if (currentCount <= maxRequests)
            {
                return false;
            }

            var elapsedSeconds = (int)(nowUtc.ToUnixTimeSeconds() % (long)window.TotalSeconds);
            retryAfterSeconds = Math.Max(1, (int)window.TotalSeconds - elapsedSeconds);
            return true;
        }

        private static TimeSpan GetConfiguredInterval(
            IConfiguration configuration,
            string configKey,
            TimeSpan fallback)
        {
            if (!int.TryParse(configuration[configKey], out var seconds) || seconds <= 0)
            {
                return fallback;
            }

            return TimeSpan.FromSeconds(seconds);
        }

        private static int GetConfiguredPositiveInt(
            IConfiguration configuration,
            string configKey,
            int fallback)
        {
            if (!int.TryParse(configuration[configKey], out var value) || value <= 0)
            {
                return fallback;
            }

            return value;
        }

        private static string ResolveUsername(
            HttpContext context,
            CreateBreakingClientLogRequest request,
            bool isDevelopment)
        {
            var source = request.Data?.Source?.Trim();
            if (isDevelopment
                && string.Equals(source, TelemetryHarnessSource, StringComparison.OrdinalIgnoreCase))
            {
                return TelemetryHarnessUsername;
            }

            var authenticatedUsername = context.User.Identity?.Name?.Trim();
            if (!string.IsNullOrWhiteSpace(authenticatedUsername))
            {
                return authenticatedUsername;
            }

            return "Unauthenticated User";
        }

        private sealed class AnonymousIngestionCounter
        {
            public int Count;
        }

        private sealed class BreakingErrorDailyDigestState
        {
            public Dictionary<string, BreakingErrorDigestEntry> Entries { get; } = new(StringComparer.Ordinal);
            public long LastSentTimestampUtc { get; set; }
        }

        private sealed class BreakingErrorDigestEntry
        {
            public string Category { get; set; } = string.Empty;
            public string EnvironmentName { get; set; } = string.Empty;
            public string ErrorCode { get; set; } = string.Empty;
            public string Feature { get; set; } = string.Empty;
            public string LastMessage { get; set; } = string.Empty;
            public long LastOccurredTimestampUtc { get; set; }
            public string LastOperationName { get; set; } = string.Empty;
            public string LastRoute { get; set; } = string.Empty;
            public string LastSource { get; set; } = string.Empty;
            public int? LastStatusCode { get; set; }
            public string LastTraceId { get; set; } = string.Empty;
            public int OccurrenceCount { get; set; }
        }
    }
}
