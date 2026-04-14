using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.Logging.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Logging.Services
{
    public class BreakingErrorWeeklyDigestService : BackgroundService
    {
        private const string DefaultAlertRecipient = "portal@atwell.com";
        private const string WeeklyDigestEnabledConfigKey = "TelemetryAlerts:BreakingWeeklyDigestEnabled";
        private const string DigestStatusFailed = "Failed";
        private const string DigestStatusQueued = "Queued";
        private const string DigestStatusProcessing = "Processing";
        private const string DigestStatusSent = "Sent";
        private const int TopSignatureLimit = 10;
        private static readonly Regex GuidTokenRegex = new(
            @"\b[0-9a-f]{8}-[0-9a-f]{4}-[1-5][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex HexTokenRegex = new(
            @"\b0x[0-9a-f]+\b",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex NumberTokenRegex = new(
            @"\b\d{3,}\b",
            RegexOptions.Compiled);
        private static readonly TimeSpan NormalCheckInterval = TimeSpan.FromDays(1);
        private static readonly TimeSpan WeeklyDigestPeriod = TimeSpan.FromDays(7);
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfiguration _configuration;
        private readonly ILogger<BreakingErrorWeeklyDigestService> _logger;

        public BreakingErrorWeeklyDigestService(
            IServiceScopeFactory scopeFactory,
            IConfiguration configuration,
            ILogger<BreakingErrorWeeklyDigestService> logger)
        {
            _scopeFactory = scopeFactory;
            _configuration = configuration;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessWeeklyDigestAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed while processing weekly breaking-error digest.");
                }

                var delay = GetNormalModeDelay(DateTimeOffset.UtcNow);
                await Task.Delay(delay, stoppingToken);
            }
        }

        private async Task ProcessWeeklyDigestAsync(CancellationToken cancellationToken)
        {
            if (!IsWeeklyDigestEnabled())
            {
                return;
            }

            if (!TryResolveAlertEmailAddresses(out var sender, out var recipient))
            {
                return;
            }

            var nowUtc = DateTimeOffset.UtcNow;
            await using var scope = _scopeFactory.CreateAsyncScope();
            var dataContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();
            var notificationQueueService = scope.ServiceProvider.GetRequiredService<INotificationQueueService>();
            await ReconcileDigestReportDispatchStatusAsync(dataContext, cancellationToken);
            var targetPeriodEndUtc = GetTargetPeriodEndUtc(nowUtc);
            var shouldProcessTargetPeriod = await ShouldProcessPeriodAsync(
                dataContext,
                targetPeriodEndUtc,
                cancellationToken);
            _logger.LogInformation(
                "Weekly digest check: NowUtc={NowUtc}, TargetPeriodEndUtc={TargetPeriodEndUtc}, ShouldProcess={ShouldProcess}",
                nowUtc.ToUnixTimeMilliseconds(),
                targetPeriodEndUtc,
                shouldProcessTargetPeriod);
            if (shouldProcessTargetPeriod)
            {
                await ProcessWeeklyDigestPeriodAsync(
                    dataContext,
                    notificationQueueService,
                    sender,
                    recipient,
                    targetPeriodEndUtc,
                    cancellationToken);
            }
        }

        private bool IsWeeklyDigestEnabled()
        {
            var configuredValue = _configuration[WeeklyDigestEnabledConfigKey];
            if (string.IsNullOrWhiteSpace(configuredValue))
            {
                return true;
            }

            return bool.TryParse(configuredValue, out var enabled) && enabled;
        }

        private bool TryResolveAlertEmailAddresses(out string sender, out string recipient)
        {
            sender = _configuration["Notifications:SystemSenderEmail"]?.Trim() ?? string.Empty;
            recipient = _configuration["EmailConfig:AdminEmail"]?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(sender))
            {
                _logger.LogWarning(
                    "Skipping weekly breaking-error digest email because Notifications:SystemSenderEmail is not configured.");
                return false;
            }

            if (string.IsNullOrWhiteSpace(recipient))
            {
                recipient = DefaultAlertRecipient;
            }

            return true;
        }

        private static long GetTargetPeriodEndUtc(DateTimeOffset nowUtc)
        {
            var currentBoundaryUtc = GetCurrentWeekBoundaryUtc(nowUtc);
            var completedBoundaryUtc = nowUtc < currentBoundaryUtc
                ? currentBoundaryUtc.Add(-WeeklyDigestPeriod)
                : currentBoundaryUtc;
            return completedBoundaryUtc.ToUnixTimeMilliseconds();
        }

        private static TimeSpan GetNormalModeDelay(DateTimeOffset nowUtc)
        {
            var nextBoundaryUtc = GetCurrentWeekBoundaryUtc(nowUtc);
            if (nextBoundaryUtc <= nowUtc)
            {
                nextBoundaryUtc = nextBoundaryUtc.Add(WeeklyDigestPeriod);
            }

            var untilNextBoundary = nextBoundaryUtc - nowUtc;
            var delay = untilNextBoundary < NormalCheckInterval ? untilNextBoundary : NormalCheckInterval;
            return delay < TimeSpan.FromMinutes(1) ? TimeSpan.FromMinutes(1) : delay;
        }

        private static async Task<bool> ShouldProcessPeriodAsync(
            UnifiedPlatformDataContext dataContext,
            long periodEndTimestampUtc,
            CancellationToken cancellationToken)
        {
            var existingReport = await dataContext.WeeklyErrorsReports
                .AsNoTracking()
                .Where(x => x.PeriodEndUtc == periodEndTimestampUtc)
                .Select(x => new
                {
                    x.Status,
                    x.NotificationId
                })
                .SingleOrDefaultAsync(cancellationToken);
            if (existingReport == null)
            {
                return true;
            }

            return existingReport.Status == DigestStatusFailed && !existingReport.NotificationId.HasValue;
        }

        private async Task ProcessWeeklyDigestPeriodAsync(
            UnifiedPlatformDataContext dataContext,
            INotificationQueueService notificationQueueService,
            string sender,
            string recipient,
            long periodEndTimestampUtc,
            CancellationToken cancellationToken)
        {
            var periodDurationMilliseconds = (long)WeeklyDigestPeriod.TotalMilliseconds;
            var periodStartTimestampUtc = periodEndTimestampUtc - periodDurationMilliseconds;
            var claimed = await TryClaimDigestReportAsync(
                dataContext,
                periodStartTimestampUtc,
                periodEndTimestampUtc,
                cancellationToken);
            if (!claimed)
            {
                return;
            }

            var logs = await dataContext.ClientLogs
                .AsNoTracking()
                .Where(x => x.TimestampUtc >= periodStartTimestampUtc && x.TimestampUtc < periodEndTimestampUtc)
                .ToListAsync(cancellationToken);
            var digestEntries = BuildDigestEntries(logs);
            var hasTestEntries = digestEntries.Any(x => x.IsTestEvent);
            var windowStartUtc = DateTimeOffset.FromUnixTimeMilliseconds(periodStartTimestampUtc);
            var windowEndUtc = DateTimeOffset.FromUnixTimeMilliseconds(periodEndTimestampUtc);
            var subject = BuildAlertSubject("Unified Platform Weekly Breaking Error Digest", hasTestEntries);
            var totalOccurrences = digestEntries.Sum(x => x.OccurrenceCount);
            _logger.LogInformation(
                "Weekly digest processing: PeriodStartUtc={PeriodStartUtc}, PeriodEndUtc={PeriodEndUtc}, RawLogCount={RawLogCount}, UniqueSignatureCount={UniqueSignatureCount}, TotalOccurrences={TotalOccurrences}",
                periodStartTimestampUtc,
                periodEndTimestampUtc,
                logs.Count,
                digestEntries.Count,
                totalOccurrences);
            var lines = BuildDigestLines(digestEntries, windowStartUtc, windowEndUtc, hasTestEntries);
            var body = string.Join(Environment.NewLine, lines);

            try
            {
                var notificationId = await notificationQueueService.QueueEmailAsync(
                    sender,
                    subject,
                    body,
                    [recipient],
                    isHtml: false,
                    priority: NotificationPriority.High);
                await MarkDigestReportQueuedAsync(
                    dataContext,
                    periodEndTimestampUtc,
                    notificationId,
                    subject,
                    hasTestEntries,
                    totalOccurrences,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to queue weekly breaking-error digest for period ending {PeriodEndUtc}.",
                    periodEndTimestampUtc);
                await MarkDigestReportFailedAsync(
                    dataContext,
                    periodEndTimestampUtc,
                    ex.Message,
                    hasTestEntries,
                    totalOccurrences,
                    cancellationToken);
            }
        }

        private static async Task<bool> TryClaimDigestReportAsync(
            UnifiedPlatformDataContext dataContext,
            long periodStartTimestampUtc,
            long periodEndTimestampUtc,
            CancellationToken cancellationToken)
        {
            var nowTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (!dataContext.Database.IsRelational())
            {
                var existingRetryableReport = await dataContext.WeeklyErrorsReports
                    .FirstOrDefaultAsync(
                        x =>
                            x.PeriodEndUtc == periodEndTimestampUtc
                            && x.Status == DigestStatusFailed
                            && x.NotificationId == null,
                        cancellationToken);
                if (existingRetryableReport != null)
                {
                    existingRetryableReport.AttemptCount++;
                    existingRetryableReport.LastAttemptUtc = nowTimestampUtc;
                    existingRetryableReport.ModifiedUtc = nowTimestampUtc;
                    existingRetryableReport.Status = DigestStatusProcessing;
                    existingRetryableReport.ErrorMessage = null;
                    await dataContext.SaveChangesAsync(cancellationToken);
                    return true;
                }
            }

            var claimedExistingRowCount = 0;
            if (dataContext.Database.IsRelational())
            {
                claimedExistingRowCount = await dataContext.WeeklyErrorsReports
                    .Where(x =>
                        x.PeriodEndUtc == periodEndTimestampUtc
                        && x.Status == DigestStatusFailed
                        && x.NotificationId == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(x => x.AttemptCount, x => x.AttemptCount + 1)
                            .SetProperty(x => x.LastAttemptUtc, x => nowTimestampUtc)
                            .SetProperty(x => x.ModifiedUtc, x => nowTimestampUtc)
                            .SetProperty(x => x.Status, x => DigestStatusProcessing)
                            .SetProperty(x => x.ErrorMessage, x => (string?)null),
                        cancellationToken);
            }
            if (claimedExistingRowCount > 0)
            {
                return true;
            }

            var reportExists = await dataContext.WeeklyErrorsReports
                .AsNoTracking()
                .AnyAsync(x => x.PeriodEndUtc == periodEndTimestampUtc, cancellationToken);
            if (reportExists)
            {
                return false;
            }

            var report = new WeeklyErrorsReport
            {
                AttemptCount = 1,
                CreatedUtc = nowTimestampUtc,
                LastAttemptUtc = nowTimestampUtc,
                ModifiedUtc = nowTimestampUtc,
                PeriodEndUtc = periodEndTimestampUtc,
                PeriodStartUtc = periodStartTimestampUtc,
                Status = DigestStatusProcessing
            };
            dataContext.WeeklyErrorsReports.Add(report);

            try
            {
                await dataContext.SaveChangesAsync(cancellationToken);
                return true;
            }
            catch (DbUpdateException)
            {
                if (!dataContext.Database.IsRelational())
                {
                    return false;
                }

                claimedExistingRowCount = await dataContext.WeeklyErrorsReports
                    .Where(x =>
                        x.PeriodEndUtc == periodEndTimestampUtc
                        && x.Status == DigestStatusFailed
                        && x.NotificationId == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(x => x.AttemptCount, x => x.AttemptCount + 1)
                            .SetProperty(x => x.LastAttemptUtc, x => nowTimestampUtc)
                            .SetProperty(x => x.ModifiedUtc, x => nowTimestampUtc)
                            .SetProperty(x => x.Status, x => DigestStatusProcessing)
                            .SetProperty(x => x.ErrorMessage, x => (string?)null),
                        cancellationToken);
                return claimedExistingRowCount > 0;
            }
        }

        private static async Task MarkDigestReportQueuedAsync(
            UnifiedPlatformDataContext dataContext,
            long periodEndTimestampUtc,
            int notificationId,
            string subject,
            bool isTest,
            int totalOccurrences,
            CancellationToken cancellationToken)
        {
            var nowTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (!dataContext.Database.IsRelational())
            {
                var fallbackReport = await dataContext.WeeklyErrorsReports
                    .FirstOrDefaultAsync(
                        x =>
                            x.PeriodEndUtc == periodEndTimestampUtc
                            && x.Status == DigestStatusProcessing
                            && x.NotificationId == null,
                        cancellationToken);
                if (fallbackReport == null)
                {
                    throw new InvalidOperationException(
                        $"Unable to atomically mark weekly digest as queued for period end {periodEndTimestampUtc}.");
                }

                fallbackReport.Status = DigestStatusQueued;
                fallbackReport.NotificationId = notificationId;
                fallbackReport.Subject = subject;
                fallbackReport.IsTest = isTest;
                fallbackReport.TotalOccurrences = totalOccurrences;
                fallbackReport.ModifiedUtc = nowTimestampUtc;
                fallbackReport.ErrorMessage = null;
                await dataContext.SaveChangesAsync(cancellationToken);
                return;
            }

            var rowsUpdated = await dataContext.WeeklyErrorsReports
                .Where(x =>
                    x.PeriodEndUtc == periodEndTimestampUtc
                    && x.Status == DigestStatusProcessing
                    && x.NotificationId == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Status, x => DigestStatusQueued)
                        .SetProperty(x => x.NotificationId, x => notificationId)
                        .SetProperty(x => x.Subject, x => subject)
                        .SetProperty(x => x.IsTest, x => isTest)
                        .SetProperty(x => x.TotalOccurrences, x => totalOccurrences)
                        .SetProperty(x => x.ModifiedUtc, x => nowTimestampUtc)
                        .SetProperty(x => x.ErrorMessage, x => (string?)null),
                    cancellationToken);
            if (rowsUpdated != 1)
            {
                throw new InvalidOperationException(
                    $"Unable to atomically mark weekly digest as queued for period end {periodEndTimestampUtc}.");
            }
        }

        private static async Task MarkDigestReportFailedAsync(
            UnifiedPlatformDataContext dataContext,
            long periodEndTimestampUtc,
            string errorMessage,
            bool isTest,
            int totalOccurrences,
            CancellationToken cancellationToken)
        {
            var nowTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var truncatedErrorMessage = TruncateForEmail(errorMessage, 4_000);
            if (!dataContext.Database.IsRelational())
            {
                var fallbackReport = await dataContext.WeeklyErrorsReports
                    .FirstOrDefaultAsync(
                        x => x.PeriodEndUtc == periodEndTimestampUtc && x.Status == DigestStatusProcessing,
                        cancellationToken);
                if (fallbackReport == null)
                {
                    throw new InvalidOperationException(
                        $"Unable to atomically mark weekly digest as failed for period end {periodEndTimestampUtc}.");
                }

                fallbackReport.Status = DigestStatusFailed;
                fallbackReport.ErrorMessage = truncatedErrorMessage;
                fallbackReport.IsTest = isTest;
                fallbackReport.TotalOccurrences = totalOccurrences;
                fallbackReport.ModifiedUtc = nowTimestampUtc;
                await dataContext.SaveChangesAsync(cancellationToken);
                return;
            }

            var rowsUpdated = await dataContext.WeeklyErrorsReports
                .Where(x => x.PeriodEndUtc == periodEndTimestampUtc && x.Status == DigestStatusProcessing)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Status, x => DigestStatusFailed)
                        .SetProperty(x => x.ErrorMessage, x => truncatedErrorMessage)
                        .SetProperty(x => x.IsTest, x => isTest)
                        .SetProperty(x => x.TotalOccurrences, x => totalOccurrences)
                        .SetProperty(x => x.ModifiedUtc, x => nowTimestampUtc),
                    cancellationToken);
            if (rowsUpdated != 1)
            {
                throw new InvalidOperationException(
                    $"Unable to atomically mark weekly digest as failed for period end {periodEndTimestampUtc}.");
            }
        }

        private static async Task ReconcileDigestReportDispatchStatusAsync(
            UnifiedPlatformDataContext dataContext,
            CancellationToken cancellationToken)
        {
            var activeReports = await dataContext.WeeklyErrorsReports
                .AsNoTracking()
                .Where(x => x.Status == DigestStatusQueued || x.Status == DigestStatusProcessing)
                .ToListAsync(cancellationToken);
            if (activeReports.Count == 0)
            {
                return;
            }

            var notificationIds = activeReports
                .Where(x => x.NotificationId.HasValue)
                .Select(x => x.NotificationId!.Value)
                .Distinct()
                .ToList();
            var notificationsById = notificationIds.Count == 0
                ? new Dictionary<int, Notification>()
                : await dataContext.Notifications
                    .AsNoTracking()
                    .Where(x => notificationIds.Contains(x.Id))
                    .ToDictionaryAsync(x => x.Id, cancellationToken);
            foreach (var report in activeReports)
            {
                if (!report.NotificationId.HasValue)
                {
                    await TransitionDigestReportToFailedAsync(
                        dataContext,
                        report.Id,
                        report.Status,
                        "Weekly digest dispatch is missing NotificationId.",
                        cancellationToken);
                    continue;
                }

                if (!notificationsById.TryGetValue(report.NotificationId.Value, out var notification))
                {
                    await TransitionDigestReportToFailedAsync(
                        dataContext,
                        report.Id,
                        report.Status,
                        $"Weekly digest notification {report.NotificationId.Value} was not found.",
                        cancellationToken);
                    continue;
                }

                var targetStatus = ResolveDigestStatusFromNotificationStatus(notification.Status);
                switch (targetStatus)
                {
                    case DigestStatusSent:
                        await TransitionDigestReportToSentAsync(
                            dataContext,
                            report.Id,
                            report.Status,
                            notification.SentTimeUtc,
                            cancellationToken);
                        break;
                    case DigestStatusFailed:
                        await TransitionDigestReportToFailedAsync(
                            dataContext,
                            report.Id,
                            report.Status,
                            notification.ErrorMessage,
                            cancellationToken);
                        break;
                    case DigestStatusQueued:
                    case DigestStatusProcessing:
                        await TransitionDigestReportToInFlightStatusAsync(
                            dataContext,
                            report.Id,
                            report.Status,
                            targetStatus,
                            notification.RetryCount + 1,
                            cancellationToken);
                        break;
                }
            }
        }

        private static string ResolveDigestStatusFromNotificationStatus(string? notificationStatus)
        {
            if (string.Equals(notificationStatus, "Sent", StringComparison.OrdinalIgnoreCase))
            {
                return DigestStatusSent;
            }

            if (string.Equals(notificationStatus, "Abandoned", StringComparison.OrdinalIgnoreCase))
            {
                return DigestStatusFailed;
            }

            if (string.Equals(notificationStatus, "Processing", StringComparison.OrdinalIgnoreCase))
            {
                return DigestStatusProcessing;
            }

            return DigestStatusQueued;
        }

        private static async Task TransitionDigestReportToSentAsync(
            UnifiedPlatformDataContext dataContext,
            long reportId,
            string expectedStatus,
            long? sentTimestampUtc,
            CancellationToken cancellationToken)
        {
            if (string.Equals(expectedStatus, DigestStatusSent, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var nowTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (!dataContext.Database.IsRelational())
            {
                var fallbackReport = await dataContext.WeeklyErrorsReports
                    .FirstOrDefaultAsync(x => x.Id == reportId && x.Status == expectedStatus, cancellationToken);
                if (fallbackReport == null)
                {
                    return;
                }

                fallbackReport.Status = DigestStatusSent;
                fallbackReport.SentUtc = sentTimestampUtc ?? nowTimestampUtc;
                fallbackReport.ErrorMessage = null;
                fallbackReport.ModifiedUtc = nowTimestampUtc;
                await dataContext.SaveChangesAsync(cancellationToken);
                return;
            }

            await dataContext.WeeklyErrorsReports
                .Where(x => x.Id == reportId && x.Status == expectedStatus)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Status, x => DigestStatusSent)
                        .SetProperty(x => x.SentUtc, x => sentTimestampUtc ?? nowTimestampUtc)
                        .SetProperty(x => x.ErrorMessage, x => (string?)null)
                        .SetProperty(x => x.ModifiedUtc, x => nowTimestampUtc),
                    cancellationToken);
        }

        private static async Task TransitionDigestReportToFailedAsync(
            UnifiedPlatformDataContext dataContext,
            long reportId,
            string expectedStatus,
            string? errorMessage,
            CancellationToken cancellationToken)
        {
            if (string.Equals(expectedStatus, DigestStatusFailed, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var nowTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (!dataContext.Database.IsRelational())
            {
                var fallbackReport = await dataContext.WeeklyErrorsReports
                    .FirstOrDefaultAsync(x => x.Id == reportId && x.Status == expectedStatus, cancellationToken);
                if (fallbackReport == null)
                {
                    return;
                }

                fallbackReport.Status = DigestStatusFailed;
                fallbackReport.NotificationId = null;
                fallbackReport.SentUtc = null;
                fallbackReport.ErrorMessage = TruncateForEmail(errorMessage, 4_000);
                fallbackReport.ModifiedUtc = nowTimestampUtc;
                await dataContext.SaveChangesAsync(cancellationToken);
                return;
            }

            await dataContext.WeeklyErrorsReports
                .Where(x => x.Id == reportId && x.Status == expectedStatus)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Status, x => DigestStatusFailed)
                        .SetProperty(x => x.NotificationId, x => (int?)null)
                        .SetProperty(x => x.SentUtc, x => (long?)null)
                        .SetProperty(x => x.ErrorMessage, x => TruncateForEmail(errorMessage, 4_000))
                        .SetProperty(x => x.ModifiedUtc, x => nowTimestampUtc),
                    cancellationToken);
        }

        private static async Task TransitionDigestReportToInFlightStatusAsync(
            UnifiedPlatformDataContext dataContext,
            long reportId,
            string expectedStatus,
            string targetStatus,
            int attemptCount,
            CancellationToken cancellationToken)
        {
            if (string.Equals(expectedStatus, targetStatus, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            var nowTimestampUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (!dataContext.Database.IsRelational())
            {
                var fallbackReport = await dataContext.WeeklyErrorsReports
                    .FirstOrDefaultAsync(x => x.Id == reportId && x.Status == expectedStatus, cancellationToken);
                if (fallbackReport == null)
                {
                    return;
                }

                fallbackReport.Status = targetStatus;
                fallbackReport.AttemptCount = attemptCount;
                fallbackReport.LastAttemptUtc = nowTimestampUtc;
                fallbackReport.ErrorMessage = null;
                fallbackReport.ModifiedUtc = nowTimestampUtc;
                await dataContext.SaveChangesAsync(cancellationToken);
                return;
            }

            await dataContext.WeeklyErrorsReports
                .Where(x => x.Id == reportId && x.Status == expectedStatus)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(x => x.Status, x => targetStatus)
                        .SetProperty(x => x.AttemptCount, x => attemptCount)
                        .SetProperty(x => x.LastAttemptUtc, x => nowTimestampUtc)
                        .SetProperty(x => x.ErrorMessage, x => (string?)null)
                        .SetProperty(x => x.ModifiedUtc, x => nowTimestampUtc),
                    cancellationToken);
        }

        private static DateTimeOffset GetCurrentWeekBoundaryUtc(DateTimeOffset nowUtc)
        {
            var daysSinceMonday = ((int)nowUtc.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            var mondayDate = nowUtc.UtcDateTime.Date.AddDays(-daysSinceMonday);
            return new DateTimeOffset(
                mondayDate.Year,
                mondayDate.Month,
                mondayDate.Day,
                12,
                0,
                0,
                TimeSpan.Zero);
        }

        private static List<WeeklyDigestEntry> BuildDigestEntries(List<ClientLog> logs)
        {
            var digestEntries = new Dictionary<string, WeeklyDigestEntry>(StringComparer.Ordinal);

            foreach (var log in logs)
            {
                if (!TryParseBreakingData(log.Data, out var data) || data == null)
                {
                    continue;
                }

                var category = ResolveCategory(data, log.LogLevel);
                var source = ResolveSourceValue(data, log.Source);
                var operationName = ResolveOperationNameValue(data, log.Source);
                var route = ResolveRouteValue(data, log.Source);
                var errorCode = data?.ErrorCode?.Trim() ?? string.Empty;
                var statusCode = ResolveStatusCode(data);
                var serverExceptionRootCauseToken = ResolveServerExceptionRootCauseToken(
                    category,
                    ResolveAdditionalDataValue(data, "serverErrorType"),
                    ResolveAdditionalDataValue(data, "serverErrorTitle"));
                var messageSignatureToken = ResolveMessageSignatureToken(log.LogMessage);
                var signature = string.Join(
                    "|",
                    NormalizeSignatureKeyValue(category),
                    NormalizeSignatureKeyValue(source),
                    NormalizeSignatureKeyValue(errorCode),
                    NormalizeSignatureKeyValue(statusCode?.ToString() ?? string.Empty),
                    NormalizeSignatureKeyValue(route),
                    NormalizeSignatureKeyValue(operationName),
                    serverExceptionRootCauseToken,
                    messageSignatureToken);
                if (!digestEntries.TryGetValue(signature, out var digestEntry))
                {
                    digestEntry = new WeeklyDigestEntry
                    {
                        Category = category,
                        ErrorCode = errorCode,
                        LastDisplayName = data?.DisplayName?.Trim() ?? string.Empty,
                        LastMessage = log.LogMessage?.Trim() ?? string.Empty,
                        LastLogLevel = log.LogLevel?.Trim() ?? string.Empty,
                        LastOccurredTimestampUtc = log.TimestampUtc,
                        LastOperationName = operationName,
                        LastRoute = route,
                        LastSource = source,
                        LastStatusCode = statusCode,
                        LastTraceId = data?.TraceId?.Trim() ?? string.Empty,
                        LastUserId = data?.UserId?.Trim() ?? string.Empty,
                        LastUsername = log.UserName?.Trim() ?? string.Empty,
                        LastServerErrorDetail = ResolveAdditionalDataValue(data, "serverErrorDetail") ?? string.Empty,
                        LastServerErrorMessage = ResolveAdditionalDataValue(data, "serverErrorMessage") ?? string.Empty,
                        LastServerErrorStackTrace = ResolveAdditionalDataValue(data, "serverErrorStackTrace") ?? string.Empty,
                        LastServerErrorTitle = ResolveAdditionalDataValue(data, "serverErrorTitle") ?? string.Empty,
                        LastServerErrorTraceId = ResolveAdditionalDataValue(data, "serverErrorTraceId") ?? string.Empty,
                        LastServerErrorType = ResolveAdditionalDataValue(data, "serverErrorType") ?? string.Empty,
                        LastServerValidationErrors = ResolveAdditionalDataValue(data, "serverValidationErrors") ?? string.Empty,
                        IsTestEvent = IsTestingPayload(data, log),
                        OccurrenceCount = 0
                    };
                    digestEntries[signature] = digestEntry;
                }

                digestEntry.OccurrenceCount += 1;
                if (log.TimestampUtc > digestEntry.LastOccurredTimestampUtc)
                {
                    digestEntry.LastOccurredTimestampUtc = log.TimestampUtc;
                    digestEntry.LastTraceId = data?.TraceId?.Trim() ?? digestEntry.LastTraceId;
                    digestEntry.LastMessage = log.LogMessage?.Trim() ?? digestEntry.LastMessage;
                    digestEntry.LastLogLevel = log.LogLevel?.Trim() ?? digestEntry.LastLogLevel;
                    digestEntry.LastSource = ResolveSourceValue(data, log.Source);
                    digestEntry.LastRoute = ResolveRouteValue(data, log.Source);
                    digestEntry.LastOperationName = ResolveOperationNameValue(data, log.Source);
                    digestEntry.LastStatusCode = statusCode ?? digestEntry.LastStatusCode;
                    digestEntry.ErrorCode = errorCode;
                    digestEntry.Category = category;
                    digestEntry.LastDisplayName = data?.DisplayName?.Trim() ?? digestEntry.LastDisplayName;
                    digestEntry.LastUserId = data?.UserId?.Trim() ?? digestEntry.LastUserId;
                    digestEntry.LastUsername = log.UserName?.Trim() ?? digestEntry.LastUsername;
                    digestEntry.LastServerErrorTitle = ResolveAdditionalDataValue(data, "serverErrorTitle") ?? digestEntry.LastServerErrorTitle;
                    digestEntry.LastServerErrorDetail = ResolveAdditionalDataValue(data, "serverErrorDetail") ?? digestEntry.LastServerErrorDetail;
                    digestEntry.LastServerErrorMessage = ResolveAdditionalDataValue(data, "serverErrorMessage") ?? digestEntry.LastServerErrorMessage;
                    digestEntry.LastServerErrorType = ResolveAdditionalDataValue(data, "serverErrorType") ?? digestEntry.LastServerErrorType;
                    digestEntry.LastServerErrorTraceId = ResolveAdditionalDataValue(data, "serverErrorTraceId") ?? digestEntry.LastServerErrorTraceId;
                    digestEntry.LastServerErrorStackTrace = ResolveAdditionalDataValue(data, "serverErrorStackTrace") ?? digestEntry.LastServerErrorStackTrace;
                    digestEntry.LastServerValidationErrors = ResolveAdditionalDataValue(data, "serverValidationErrors") ?? digestEntry.LastServerValidationErrors;
                }

                digestEntry.IsTestEvent = digestEntry.IsTestEvent || IsTestingPayload(data, log);
            }

            return digestEntries.Values
                .OrderByDescending(x => x.OccurrenceCount)
                .ThenByDescending(x => x.LastOccurredTimestampUtc)
                .ToList();
        }

        private static List<string> BuildDigestLines(
            List<WeeklyDigestEntry> digestEntries,
            DateTimeOffset windowStartUtc,
            DateTimeOffset windowEndUtc,
            bool hasTestEntries)
        {
            var totalOccurrences = digestEntries.Sum(x => x.OccurrenceCount);
            var distinctStatusCount = digestEntries
                .Select(x => x.LastStatusCode?.ToString() ?? "unknown")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            var distinctCategoryCount = digestEntries
                .Select(x => ResolveEmailValue(x.Category))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            var distinctRouteCount = digestEntries
                .Select(x => ResolveEmailValue(x.LastRoute))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count();
            var sourceBreakdown = BuildBreakdown(
                digestEntries,
                x => ResolveEmailValue(x.LastSource));
            var sourceRouteBreakdown = BuildBreakdown(
                digestEntries,
                x => $"{ResolveEmailValue(x.LastSource)} @ {ResolveEmailValue(x.LastRoute)}");
            var distinctSourceCount = sourceBreakdown.Count;
            var topSource = sourceBreakdown.FirstOrDefault();
            var topSourceRoute = sourceRouteBreakdown.FirstOrDefault();
            var topDigestEntries = digestEntries.Take(TopSignatureLimit).ToList();
            var lines = new List<string>
            {
                "Weekly breaking error digest.",
                string.Empty,
                "Schedule: Monday 12:00 UTC",
                $"ReportWindowStartUtc: {windowStartUtc:O}",
                $"ReportWindowEndUtc: {windowEndUtc:O}",
                $"UniqueSignatures: {digestEntries.Count}",
                $"TotalOccurrences: {totalOccurrences}",
                string.Empty
            };

            if (hasTestEntries)
            {
                lines.Insert(0, "TEST EVENT: This digest includes test-generated telemetry entries.");
                lines.Insert(1, string.Empty);
            }

            lines.Add("Summary Breakdown:");
            lines.Add($"- By Status: {distinctStatusCount} distinct values");
            lines.Add($"- By Category: {distinctCategoryCount} distinct values");
            lines.Add($"- By Route: {distinctRouteCount} distinct values");
            lines.Add($"- By Source: {distinctSourceCount} distinct values");
            lines.Add($"- Top Source: {FormatTopBreakdown(topSource, totalOccurrences)}");
            lines.Add($"- Top Source + Route: {FormatTopBreakdown(topSourceRoute, totalOccurrences)}");
            lines.Add(string.Empty);
            lines.Add("Top Signatures:");
            if (digestEntries.Count == 0)
            {
                lines.Add("No breaking error events were recorded in this window.");
                return lines;
            }

            for (var i = 0; i < topDigestEntries.Count; i++)
            {
                var digestEntry = topDigestEntries[i];
                var occurredUtc = DateTimeOffset.FromUnixTimeMilliseconds(digestEntry.LastOccurredTimestampUtc).UtcDateTime;
                var hasBackendErrorDetails = HasBackendErrorDetails(digestEntry);
                var serverErrorContext = hasBackendErrorDetails
                    ? $" | ServerErrorTitle={ResolveEmailValue(digestEntry.LastServerErrorTitle)}"
                        + $" | ServerErrorMessage={ResolveEmailValue(digestEntry.LastServerErrorMessage)}"
                        + $" | ServerErrorDetail={ResolveEmailValue(digestEntry.LastServerErrorDetail)}"
                        + $" | ServerErrorType={ResolveEmailValue(digestEntry.LastServerErrorType)}"
                        + $" | ServerErrorTraceId={ResolveEmailValue(digestEntry.LastServerErrorTraceId)}"
                        + $" | ServerValidationErrors={ResolveEmailValue(digestEntry.LastServerValidationErrors)}"
                        + $" | ServerErrorStackTrace={ResolveEmailValue(TruncateForEmail(digestEntry.LastServerErrorStackTrace, 1_200))}"
                    : string.Empty;
                lines.Add(
                    $"Signature {i + 1}: Count={digestEntry.OccurrenceCount}"
                    + $" | Level={ResolveEmailValue(digestEntry.LastLogLevel)}"
                    + $" | Category={ResolveEmailValue(digestEntry.Category)}"
                    + $" | Status={digestEntry.LastStatusCode?.ToString() ?? "unknown"}"
                    + $" | ErrorCode={ResolveEmailValue(digestEntry.ErrorCode)}"
                    + $" | Source={ResolveEmailValue(digestEntry.LastSource)}"
                    + $" | Route={ResolveEmailValue(digestEntry.LastRoute)}"
                    + $" | Operation={ResolveEmailValue(digestEntry.LastOperationName)}"
                    + $" | LastOccurredUtc={occurredUtc:O}"
                    + $" | TraceId={ResolveEmailValue(digestEntry.LastTraceId)}"
                    + $" | IsTestEvent={digestEntry.IsTestEvent}"
                    + $" | DisplayName={ResolveDisplayName(digestEntry.LastDisplayName, digestEntry.LastUsername)}"
                    + $" | UserId={ResolveEmailValue(digestEntry.LastUserId)}{serverErrorContext}"
                    + $" | Message={ResolveEmailValue(digestEntry.LastMessage)}");
            }

            return lines;
        }

        private static List<(string Label, int Count)> BuildBreakdown(
            IEnumerable<WeeklyDigestEntry> digestEntries,
            Func<WeeklyDigestEntry, string> keySelector)
        {
            return digestEntries
                .GroupBy(keySelector, StringComparer.OrdinalIgnoreCase)
                .Select(group => (Label: group.Key, Count: group.Sum(x => x.OccurrenceCount)))
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Label, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string FormatTopBreakdown((string Label, int Count) topBreakdown, int totalOccurrences)
        {
            if (string.IsNullOrWhiteSpace(topBreakdown.Label))
            {
                return "none";
            }

            return $"{topBreakdown.Label} ({topBreakdown.Count} occurrences, {FormatPercentage(topBreakdown.Count, totalOccurrences)})";
        }

        private static string FormatPercentage(int count, int total)
        {
            if (total <= 0)
            {
                return "0.0%";
            }

            return $"{(count * 100d / total):0.0}%";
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

        private static bool TryParseBreakingData(string? serializedData, out BreakingClientLogDataRequest? data)
        {
            data = null;
            if (string.IsNullOrWhiteSpace(serializedData))
            {
                return false;
            }

            try
            {
                data = JsonSerializer.Deserialize<BreakingClientLogDataRequest>(
                    serializedData,
                    new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });
                return data != null;
            }
            catch
            {
                return false;
            }
        }

        private static string? ResolveAdditionalDataValue(BreakingClientLogDataRequest? data, string key)
        {
            if (data?.AdditionalData is null)
            {
                return null;
            }

            if (!data.AdditionalData.TryGetValue(key, out var value))
            {
                return null;
            }

            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number => value.ToString(),
                JsonValueKind.True => bool.TrueString,
                JsonValueKind.False => bool.FalseString,
                JsonValueKind.Object => value.GetRawText(),
                JsonValueKind.Array => value.GetRawText(),
                _ => null
            };
        }

        private static string BuildAlertSubject(string baseSubject, bool isTestEvent)
        {
            return isTestEvent ? $"[TEST] {baseSubject}" : baseSubject;
        }

        private static bool IsTestingPayload(BreakingClientLogDataRequest data, string? message)
        {
            if (ContainsTestToken(data.Source))
            {
                return true;
            }

            if (ContainsTestToken(data.OperationName))
            {
                return true;
            }

            if (ContainsTestToken(message))
            {
                return true;
            }

            if (ContainsTestToken(ResolveAdditionalDataValue(data, "testType")))
            {
                return true;
            }

            if (ContainsTestToken(ResolveAdditionalDataValue(data, "scenario")))
            {
                return true;
            }

            return false;
        }

        private static bool IsTestingPayload(BreakingClientLogDataRequest? data, ClientLog log)
        {
            if (data != null && IsTestingPayload(data, log.LogMessage))
            {
                return true;
            }

            if (ContainsTestToken(log.Source))
            {
                return true;
            }

            if (ContainsTestToken(log.LogMessage))
            {
                return true;
            }

            return ContainsTestToken(log.UserName);
        }

        private static bool IsExceptionLevel(string? logLevel)
        {
            return string.Equals(logLevel?.Trim(), "Error", StringComparison.OrdinalIgnoreCase)
                || string.Equals(logLevel?.Trim(), "Critical", StringComparison.OrdinalIgnoreCase)
                || string.Equals(logLevel?.Trim(), "Fatal", StringComparison.OrdinalIgnoreCase);
        }

        private static string ResolveCategory(BreakingClientLogDataRequest? data, string? logLevel)
        {
            if (!string.IsNullOrWhiteSpace(data?.Category))
            {
                return data.Category.Trim();
            }

            return IsExceptionLevel(logLevel) ? "server.exception" : string.Empty;
        }

        private static string ResolveSourceValue(BreakingClientLogDataRequest? data, string? source)
        {
            if (!string.IsNullOrWhiteSpace(data?.Source))
            {
                return data.Source.Trim();
            }

            return source?.Trim() ?? string.Empty;
        }

        private static string ResolveServerExceptionRootCauseToken(
            string category,
            string? serverErrorType,
            string? serverErrorTitle)
        {
            if (!string.Equals(category, "server.exception", StringComparison.OrdinalIgnoreCase))
            {
                return string.Empty;
            }

            var normalizedType = NormalizeSignatureKeyValue(serverErrorType);
            var normalizedTitle = ResolveMessageSignatureToken(serverErrorTitle);
            if (string.IsNullOrWhiteSpace(normalizedType) && string.IsNullOrWhiteSpace(normalizedTitle))
            {
                return string.Empty;
            }

            return $"{normalizedType}:{normalizedTitle}";
        }

        private static string ResolveMessageSignatureToken(string? message)
        {
            var normalized = NormalizeSignatureKeyValue(message);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return string.Empty;
            }

            normalized = GuidTokenRegex.Replace(normalized, "{guid}");
            normalized = HexTokenRegex.Replace(normalized, "{hex}");
            normalized = NumberTokenRegex.Replace(normalized, "{n}");
            return normalized.Length <= 180 ? normalized : normalized[..180];
        }

        private static string NormalizeSignatureKeyValue(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return string.Empty;
            }

            var normalized = value
                .Replace('\r', ' ')
                .Replace('\n', ' ')
                .Replace('\t', ' ')
                .Trim()
                .ToLowerInvariant();
            while (normalized.Contains("  ", StringComparison.Ordinal))
            {
                normalized = normalized.Replace("  ", " ", StringComparison.Ordinal);
            }

            return normalized.Replace("|", "/", StringComparison.Ordinal);
        }

        private static string ResolveOperationNameValue(BreakingClientLogDataRequest? data, string? source)
        {
            if (!string.IsNullOrWhiteSpace(data?.OperationName))
            {
                return data.OperationName.Trim();
            }

            return source?.Trim() ?? string.Empty;
        }

        private static string ResolveRouteValue(BreakingClientLogDataRequest? data, string? logSource)
        {
            if (TryResolveRoute(data?.NormalizedRoute, allowPlainPath: true, out var route))
            {
                return route;
            }

            if (TryResolveRoute(data?.Url, allowPlainPath: true, out route))
            {
                return route;
            }

            if (TryResolveRoute(logSource, allowPlainPath: false, out route))
            {
                return route;
            }

            return "/";
        }

        private static bool TryResolveRoute(
            string? rawValue,
            bool allowPlainPath,
            out string route)
        {
            route = string.Empty;
            if (string.IsNullOrWhiteSpace(rawValue))
            {
                return false;
            }

            var value = rawValue.Trim();
            if (Uri.TryCreate(value, UriKind.Absolute, out var absoluteUri))
            {
                return NormalizeResolvedRoute(absoluteUri.AbsolutePath, out route);
            }

            if (!allowPlainPath && !value.StartsWith('/'))
            {
                return false;
            }

            var queryIndex = value.IndexOf('?');
            if (queryIndex >= 0)
            {
                value = value[..queryIndex];
            }

            var fragmentIndex = value.IndexOf('#');
            if (fragmentIndex >= 0)
            {
                value = value[..fragmentIndex];
            }

            return NormalizeResolvedRoute(value, out route);
        }

        private static bool NormalizeResolvedRoute(
            string? rawRoute,
            out string route)
        {
            route = string.Empty;
            if (string.IsNullOrWhiteSpace(rawRoute))
            {
                return false;
            }

            var value = rawRoute.Trim();
            if (!value.StartsWith('/'))
            {
                value = $"/{value}";
            }

            if (value.Length > 1)
            {
                value = value.TrimEnd('/');
            }

            route = string.IsNullOrWhiteSpace(value) ? "/" : value;
            return true;
        }

        private static bool ContainsTestToken(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = value.Trim().ToLowerInvariant();
            if (normalized.Contains("full-system-test", StringComparison.Ordinal)
                || normalized.Contains("errorsystemtest", StringComparison.Ordinal)
                || normalized.Contains("demo-module-full-test", StringComparison.Ordinal))
            {
                return true;
            }

            return normalized.Equals("test", StringComparison.Ordinal)
                || normalized.StartsWith("test-", StringComparison.Ordinal)
                || normalized.StartsWith("test_", StringComparison.Ordinal)
                || normalized.StartsWith("test.", StringComparison.Ordinal)
                || normalized.Contains("-test", StringComparison.Ordinal)
                || normalized.Contains("_test", StringComparison.Ordinal)
                || normalized.Contains(".test", StringComparison.Ordinal)
                || normalized.Contains(" test ", StringComparison.Ordinal);
        }

        private static bool HasBackendErrorDetails(WeeklyDigestEntry digestEntry)
        {
            return
                IsMeaningfulBackendErrorValue(digestEntry.LastServerErrorTitle)
                || IsMeaningfulBackendErrorValue(digestEntry.LastServerErrorMessage)
                || IsMeaningfulBackendErrorValue(digestEntry.LastServerErrorDetail)
                || IsMeaningfulBackendErrorValue(digestEntry.LastServerErrorType)
                || IsMeaningfulBackendErrorValue(digestEntry.LastServerValidationErrors)
                || IsMeaningfulBackendErrorValue(digestEntry.LastServerErrorStackTrace);
        }

        private static bool IsMeaningfulBackendErrorValue(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }

            var normalized = value.Trim().ToLowerInvariant();
            if (normalized.StartsWith("not-applicable", StringComparison.Ordinal)
                || normalized.Equals("not applicable", StringComparison.Ordinal)
                || normalized.Equals("unknown", StringComparison.Ordinal)
                || normalized.Equals("n/a", StringComparison.Ordinal)
                || normalized.Equals("na", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }

        private static string ResolveDisplayName(string? displayName, string? username)
        {
            if (!string.IsNullOrWhiteSpace(displayName))
            {
                return displayName.Trim();
            }

            return ResolveEmailValue(username);
        }

        private static string ResolveEmailValue(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "unknown";
            }

            var normalized = value
                .Replace('\r', ' ')
                .Replace('\n', ' ')
                .Replace('\t', ' ')
                .Trim();
            while (normalized.Contains("  ", StringComparison.Ordinal))
            {
                normalized = normalized.Replace("  ", " ", StringComparison.Ordinal);
            }

            normalized = normalized.Replace("|", "/", StringComparison.Ordinal);
            return string.IsNullOrWhiteSpace(normalized) ? "unknown" : normalized;
        }

        private static string? TruncateForEmail(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return value;
            }

            return value.Length <= maxLength
                ? value
                : $"{value[..maxLength]}...";
        }

        private sealed class WeeklyDigestEntry
        {
            public string Category { get; set; } = string.Empty;
            public string ErrorCode { get; set; } = string.Empty;
            public string LastDisplayName { get; set; } = string.Empty;
            public string LastLogLevel { get; set; } = string.Empty;
            public string LastMessage { get; set; } = string.Empty;
            public long LastOccurredTimestampUtc { get; set; }
            public string LastOperationName { get; set; } = string.Empty;
            public string LastRoute { get; set; } = string.Empty;
            public string LastSource { get; set; } = string.Empty;
            public int? LastStatusCode { get; set; }
            public string LastServerErrorDetail { get; set; } = string.Empty;
            public string LastServerErrorMessage { get; set; } = string.Empty;
            public string LastServerErrorStackTrace { get; set; } = string.Empty;
            public string LastServerErrorTitle { get; set; } = string.Empty;
            public string LastServerErrorTraceId { get; set; } = string.Empty;
            public string LastServerErrorType { get; set; } = string.Empty;
            public string LastServerValidationErrors { get; set; } = string.Empty;
            public string LastTraceId { get; set; } = string.Empty;
            public string LastUserId { get; set; } = string.Empty;
            public string LastUsername { get; set; } = string.Empty;
            public bool IsTestEvent { get; set; }
            public int OccurrenceCount { get; set; }
        }
    }
}
