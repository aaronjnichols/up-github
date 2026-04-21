using System.Text.Json;
using Azure;
using Azure.Identity;
using Azure.Monitor.Query.Logs;
using Azure.Monitor.Query.Logs.Models;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.WebApi.Modules.Support.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Support.Services;

public class TrendingService : ITrendingService
{
    private const byte ArchivedArticleStatus = 1;

    private readonly UnifiedPlatformDataContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TrendingService> _logger;
    private readonly LogsQueryClient _logsQueryClient;

    private sealed record BreakingLogDataProjection(
        string? Category,
        string? ErrorCode,
        string? Feature,
        string? NormalizedRoute,
        string? OperationName,
        string? RequestId,
        string? RequestIdSource,
        string? Source,
        string? TraceId,
        string? UserId,
        string? DisplayName
    );

    public TrendingService(
        UnifiedPlatformDataContext context,
        IConfiguration configuration,
        ILogger<TrendingService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
        _logsQueryClient = CreateLogsQueryClient();
    }

    private static LogsQueryClient CreateLogsQueryClient()
    {
        var credential = new ManagedIdentityCredential();

        return new LogsQueryClient(credential);
    }

    private static DateTimeOffset ParseTimestamp(JsonElement item)
    {
        if (!item.TryGetProperty("timestamp", out var timestamp))
            return DateTimeOffset.UtcNow;

        if (timestamp.ValueKind == JsonValueKind.String
            && DateTimeOffset.TryParse(timestamp.GetString(), out var parsed))
        {
            return parsed;
        }

        if (timestamp.ValueKind == JsonValueKind.Number
            && timestamp.TryGetInt64(out var unixTimeMilliseconds))
        {
            return DateTimeOffset.FromUnixTimeMilliseconds(unixTimeMilliseconds);
        }

        return DateTimeOffset.UtcNow;
    }

    private static string? ParseStringProperty(JsonElement item, string propertyName)
    {
        if (!item.TryGetProperty(propertyName, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;

        return value.ValueKind == JsonValueKind.String ? value.GetString() : value.ToString();
    }

    private static BreakingLogDataProjection ParseBreakingLogData(string? serializedData)
    {
        if (string.IsNullOrWhiteSpace(serializedData))
        {
            return new BreakingLogDataProjection(
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null
            );
        }

        try
        {
            using var document = JsonDocument.Parse(serializedData);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return new BreakingLogDataProjection(
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null
                );
            }

            return new BreakingLogDataProjection(
                ParseStringProperty(root, "category"),
                ParseStringProperty(root, "errorCode"),
                ParseStringProperty(root, "feature"),
                ParseStringProperty(root, "normalizedRoute"),
                ParseStringProperty(root, "operationName"),
                ParseStringProperty(root, "requestId"),
                ParseStringProperty(root, "requestIdSource"),
                ParseStringProperty(root, "source"),
                ParseStringProperty(root, "traceId"),
                ParseStringProperty(root, "userId"),
                ParseStringProperty(root, "displayName")
            );
        }
        catch
        {
            return new BreakingLogDataProjection(
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null
            );
        }
    }

    private static bool TryGetRecentErrorsArray(string recentErrorsJson, out JsonElement array)
    {
        array = default;

        try
        {
            using var document = JsonDocument.Parse(recentErrorsJson);
            var root = document.RootElement;

            if (root.ValueKind == JsonValueKind.Array)
            {
                array = root.Clone();
                return true;
            }

            if (root.ValueKind != JsonValueKind.String)
                return false;

            var nestedJson = root.GetString();
            if (string.IsNullOrWhiteSpace(nestedJson))
                return false;

            using var nestedDocument = JsonDocument.Parse(nestedJson);
            if (nestedDocument.RootElement.ValueKind != JsonValueKind.Array)
                return false;

            array = nestedDocument.RootElement.Clone();
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string ExtractBaseErrorCode(string errorCode)
    {
        if (string.IsNullOrWhiteSpace(errorCode))
            return string.Empty;

        var separatorIndex = errorCode.IndexOf('|');
        return separatorIndex > 0 ? errorCode[..separatorIndex] : errorCode;
    }

    private static DateTimeOffset ParseDateTimeOffset(object? value)
    {
        if (value is DateTimeOffset dateTimeOffset)
            return dateTimeOffset;

        if (value is DateTime dateTime)
            return new DateTimeOffset(dateTime);

        if (DateTimeOffset.TryParse(value?.ToString(), out var parsedDateTimeOffset))
            return parsedDateTimeOffset;

        return DateTimeOffset.UtcNow;
    }

    private static string? ParseStringValue(object? value)
    {
        return value?.ToString();
    }

    private async Task<Response<LogsQueryResult>> QueryApplicationInsightsAsync(
        string query,
        CancellationToken cancellationToken)
    {
        var workspaceId = _configuration["ApplicationInsights:WorkspaceId"];
        if (string.IsNullOrWhiteSpace(workspaceId))
            throw new InvalidOperationException("Application Insights WorkspaceId is not configured.");

        if (!Guid.TryParse(workspaceId, out _))
        {
            throw new InvalidOperationException(
                $"Application Insights WorkspaceId must be the Log Analytics Workspace ID (GUID). Provided value '{workspaceId}' is not a GUID.");
        }

        var queryOptions = new LogsQueryOptions
        {
            AllowPartialErrors = true
        };
        try
        {
            return await _logsQueryClient.QueryWorkspaceAsync(
                workspaceId,
                query,
                new LogsQueryTimeRange(TimeSpan.FromDays(7)),
                queryOptions,
                cancellationToken: cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Application Insights Workspace query failed. WorkspaceId: {WorkspaceId}", workspaceId);
            throw;
        }
    }

    public async Task<Result<IEnumerable<TrendingIssueDto>>> GetTrendingAsync()
    {
        // Get the latest snapshot capture time
        var latestCaptureTime = await _context.TrendingIssueSnapshots
            .OrderByDescending(s => s.CapturedAt)
            .Select(s => s.CapturedAt)
            .FirstOrDefaultAsync();

        if (latestCaptureTime == 0)
        {
            _logger.LogInformation("No trending snapshots available");
            return Enumerable.Empty<TrendingIssueDto>().ToList();
        }

        // Get snapshots from the latest capture
        var snapshots = await _context.TrendingIssueSnapshots
            .Where(s => s.CapturedAt == latestCaptureTime)
            .OrderByDescending(s => s.Count)
            .Take(10)
            .ToListAsync();
        var snapshotErrorCodes = snapshots
            .Select(snapshot => snapshot.ErrorCode)
            .Where(errorCode => !string.IsNullOrWhiteSpace(errorCode))
            .Distinct()
            .ToList();
        var mappingLookupCodes = snapshotErrorCodes
            .SelectMany(errorCode =>
            {
                var baseErrorCode = ExtractBaseErrorCode(errorCode);
                return string.Equals(baseErrorCode, errorCode, StringComparison.OrdinalIgnoreCase)
                    ? new[] { errorCode }
                    : new[] { errorCode, baseErrorCode };
            })
            .Distinct()
            .ToList();
        var mappings = await _context.ErrorCodeMappings
            .Where(mapping =>
                mappingLookupCodes.Contains(mapping.ErrorCode)
                && mapping.IsActive
                && mapping.Article.Status != ArchivedArticleStatus)
            .Include(mapping => mapping.Article)
            .ToListAsync();
        var mappingsByErrorCode = mappings
            .GroupBy(mapping => mapping.ErrorCode)
            .ToDictionary(group => group.Key, group => group.ToList());

        var results = new List<TrendingIssueDto>();

        foreach (var snapshot in snapshots)
        {
            var issueMappings = mappingsByErrorCode.GetValueOrDefault(snapshot.ErrorCode) ?? [];
            if (issueMappings.Count == 0)
            {
                var baseErrorCode = ExtractBaseErrorCode(snapshot.ErrorCode);
                if (!string.IsNullOrWhiteSpace(baseErrorCode)
                    && !string.Equals(baseErrorCode, snapshot.ErrorCode, StringComparison.OrdinalIgnoreCase))
                {
                    issueMappings = mappingsByErrorCode.GetValueOrDefault(baseErrorCode) ?? [];
                }
            }
            var primaryMapping = issueMappings.FirstOrDefault();
            var hasArticle = issueMappings.Count > 0;
            var articleId = primaryMapping?.ArticleId;
            var articleTitle = primaryMapping?.Article?.Title;
            var articleSlug = primaryMapping?.Article?.Slug;
            var linkedArticles = issueMappings
                .Where(mapping => mapping.Article != null)
                .Select(mapping => new TrendingIssueLinkedArticleDto(
                    mapping.Article!.Id,
                    mapping.Article.Title,
                    mapping.Article.Slug))
                .ToList();
            var displayText = primaryMapping?.Description ?? snapshot.DisplayText;
            var recentErrors = new List<TrendingIssueRecentErrorDto>();

            if (!string.IsNullOrWhiteSpace(snapshot.RecentErrorsJson))
            {
                if (TryGetRecentErrorsArray(snapshot.RecentErrorsJson, out var recentErrorsArray))
                {
                    foreach (var item in recentErrorsArray.EnumerateArray())
                    {
                        recentErrors.Add(new TrendingIssueRecentErrorDto(
                            ParseTimestamp(item),
                            ParseStringProperty(item, "operationName"),
                            ParseStringProperty(item, "exceptionType"),
                            ParseStringProperty(item, "message")));
                    }
                }
            }

            results.Add(new TrendingIssueDto(
                snapshot.ErrorCode,
                displayText,
                primaryMapping?.Description ?? snapshot.Title,
                snapshot.Summary,
                snapshot.Count,
                snapshot.AffectedUsers,
                snapshot.FirstSeen,
                snapshot.LastSeen,
                snapshot.TopOperationName,
                snapshot.TopExceptionType,
                snapshot.DeltaCount,
                snapshot.PercentChange,
                recentErrors,
                hasArticle,
                articleId,
                articleTitle,
                articleSlug,
                linkedArticles
            ));
        }

        return results;
    }

    public async Task<Result<IEnumerable<RecentApplicationInsightsErrorDto>>> GetMostRecentApplicationInsightsErrorsAsync()
    {
        var query = $@"
                let timeRange = 7d;
                let customEventUsers = AppEvents
                | where TimeGenerated > ago(timeRange)
                | extend Dims=coalesce(
                            column_ifexists('Properties', dynamic({{}})),
                            column_ifexists('CustomDimensions', dynamic({{}}))
                         )
                | extend OperationId=tostring(coalesce(
                            column_ifexists('OperationId', ''),
                            column_ifexists('operation_Id', '')
                         )),
                         UserDisplay=tostring(coalesce(
                            Dims.displayName,
                            Dims.DisplayName,
                            Dims.userId,
                            Dims.UserId,
                            Dims.Username,
                            Dims.username,
                            Dims.UserName
                         )),
                         NormalizedRoute=tostring(coalesce(
                            Dims.normalizedRoute,
                            Dims.NormalizedRoute,
                            Dims.route,
                            Dims.Route
                         )),
                         Feature=tostring(coalesce(
                            Dims.feature,
                            Dims.Feature
                         )),
                         TraceId=tostring(coalesce(
                            Dims.traceId,
                            Dims.TraceId
                         )),
                         RequestId=tostring(coalesce(
                            Dims.requestId,
                            Dims.RequestId
                         ))
                | where isnotempty(OperationId) and isnotempty(UserDisplay)
                | summarize arg_max(TimeGenerated, UserDisplay, NormalizedRoute, Feature, TraceId, RequestId) by OperationId;
                let exceptionBase = AppExceptions
                | where TimeGenerated > ago(timeRange)
                | extend Dims=coalesce(
                            column_ifexists('Properties', dynamic({{}})),
                            column_ifexists('CustomDimensions', dynamic({{}}))
                         )
                | extend OperationName=tostring(coalesce(column_ifexists('OperationName', ''), column_ifexists('operation_Name', ''))),
                         OperationId=tostring(coalesce(column_ifexists('OperationId', ''), column_ifexists('operation_Id', ''))),
                         SessionId=tostring(coalesce(column_ifexists('SessionId', ''), column_ifexists('session_Id', '')))
                | join kind=leftouter customEventUsers on OperationId
                | project Timestamp=TimeGenerated, Source='Exception',
                         ErrorCode=tostring(coalesce(ProblemId, Type, 'UnknownException')),
                         OperationName=tostring(OperationName), ExceptionType=tostring(Type),
                         NormalizedRoute=tostring(coalesce(
                            Dims.normalizedRoute,
                            Dims.NormalizedRoute,
                            NormalizedRoute,
                            Dims.route,
                            Dims.Route
                         )),
                         Feature=tostring(coalesce(
                            Dims.feature,
                            Dims.Feature,
                            Feature
                         )),
                         TraceId=tostring(coalesce(
                            Dims.traceId,
                            Dims.TraceId,
                            TraceId,
                            OperationId
                         )),
                         RequestId=tostring(coalesce(
                            Dims.requestId,
                            Dims.RequestId,
                            RequestId
                         )),
                         Message=tostring(OuterMessage),
                         UserDisplay=tostring(coalesce(
                            Dims.displayName,
                            Dims.DisplayName,
                            Dims.userId,
                            Dims.UserId,
                            Dims.Username,
                            Dims.username,
                            Dims.UserName,
                            UserDisplay
                         ));
                let requestBase = AppRequests
                | where TimeGenerated > ago(timeRange)
                | where Success == false
                | extend Dims=coalesce(
                            column_ifexists('Properties', dynamic({{}})),
                            column_ifexists('CustomDimensions', dynamic({{}}))
                         )
                | extend OperationName=tostring(Name),
                         OperationId=tostring(coalesce(column_ifexists('OperationId', ''), column_ifexists('operation_Id', ''))),
                         SessionId=tostring(coalesce(column_ifexists('SessionId', ''), column_ifexists('session_Id', '')))
                | join kind=leftouter customEventUsers on OperationId
                | project Timestamp=TimeGenerated, Source='RequestFailure',
                         ErrorCode=tostring(ResultCode), OperationName=tostring(Name),
                         ExceptionType='RequestFailure',
                         NormalizedRoute=tostring(coalesce(
                            Dims.normalizedRoute,
                            Dims.NormalizedRoute,
                            NormalizedRoute,
                            Dims.route,
                            Dims.Route
                         )),
                         Feature=tostring(coalesce(
                            Dims.feature,
                            Dims.Feature,
                            Feature
                         )),
                         TraceId=tostring(coalesce(
                            Dims.traceId,
                            Dims.TraceId,
                            TraceId,
                            OperationId
                         )),
                         RequestId=tostring(coalesce(
                            Dims.requestId,
                            Dims.RequestId,
                            RequestId
                         )),
                         Message=tostring(Name),
                         UserDisplay=tostring(coalesce(
                            Dims.displayName,
                            Dims.DisplayName,
                            Dims.userId,
                            Dims.UserId,
                            Dims.Username,
                            Dims.username,
                            Dims.UserName,
                            UserDisplay
                         ));
                union exceptionBase, requestBase
                | top 500 by Timestamp desc
                | project Timestamp, Source, ErrorCode, OperationName, NormalizedRoute, Feature, TraceId, RequestId, ExceptionType, Message, UserDisplay
            ";

        try
        {
            var response = await QueryApplicationInsightsAsync(query, CancellationToken.None);
            _logger.LogInformation("Recent App Insights errors query status: {Status}", response.Value.Status);
            if (response.Value.Status != LogsQueryResultStatus.Success
                && response.Value.Status != LogsQueryResultStatus.PartialFailure)
            {
                return Result.Failure<IEnumerable<RecentApplicationInsightsErrorDto>>(
                    Error.Internal(response.Value.Error?.Message ?? "Application Insights query failed."));
            }

            var rows = response.Value.Table?.Rows ?? [];
            var result = rows.Select(row => new RecentApplicationInsightsErrorDto(
                ParseDateTimeOffset(row["Timestamp"]),
                ParseStringValue(row["Source"]) ?? "Unknown",
                ParseStringValue(row["ErrorCode"]),
                ParseStringValue(row["OperationName"]),
                ParseStringValue(row["NormalizedRoute"]),
                ParseStringValue(row["Feature"]),
                ParseStringValue(row["TraceId"]),
                ParseStringValue(row["RequestId"]),
                ParseStringValue(row["ExceptionType"]),
                ParseStringValue(row["Message"]),
                ParseStringValue(row["UserDisplay"])
            )).ToList();

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve most recent Application Insights errors.");
            return Result.Failure<IEnumerable<RecentApplicationInsightsErrorDto>>(
                Error.Internal($"Failed to retrieve most recent Application Insights errors. {ex.Message}"));
        }
    }

    public async Task<Result<IEnumerable<RecentBreakingClientLogDto>>> GetMostRecentBreakingLogsAsync()
    {
        try
        {
            var logs = await _context.ClientLogs
                .Where(log => log.LogLevel.ToLower() == "error")
                .OrderByDescending(log => log.TimestampUtc)
                .Take(10)
                .ToListAsync();

            var result = logs.Select(log =>
            {
                var logData = ParseBreakingLogData(log.Data);

                return new RecentBreakingClientLogDto(
                    log.Id,
                    log.TimestampUtc,
                    log.LogLevel,
                    log.LogMessage,
                    logData.Source ?? log.Source,
                    logData.Category,
                    logData.NormalizedRoute,
                    logData.OperationName,
                    logData.Feature,
                    logData.TraceId,
                    logData.RequestId,
                    logData.RequestIdSource,
                    logData.ErrorCode,
                    logData.UserId,
                    logData.DisplayName ?? log.UserName
                );
            }).ToList();

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve most recent breaking client logs.");
            return Result.Failure<IEnumerable<RecentBreakingClientLogDto>>(
                Error.Internal("Failed to retrieve most recent breaking client logs."));
        }
    }

    public async Task<Result<IEnumerable<RecentPageUsageEventDto>>> GetMostRecentPageUsageEventsAsync()
    {
        var query = $@"
                let timeRange = 7d;
                AppEvents
                | where TimeGenerated > ago(timeRange)
                | extend EventName=tostring(coalesce(
                            column_ifexists('Name', ''),
                            column_ifexists('name', '')
                         ))
                | where EventName in ('PageLoad', 'PageLeave')
                | extend Dims=coalesce(
                            column_ifexists('Properties', dynamic({{}})),
                            column_ifexists('CustomDimensions', dynamic({{}}))
                         )
                | extend UserDisplay=tostring(coalesce(
                            Dims.displayName,
                            Dims.DisplayName,
                            Dims.userId,
                            Dims.UserId,
                            Dims.Username,
                            Dims.username,
                            Dims.userName,
                            Dims.UserName
                         )),
                         Page=tostring(coalesce(
                            Dims.Page,
                            Dims.page,
                            Dims.Route,
                            Dims.route,
                            Dims.Path,
                            Dims.path,
                            Dims.Url,
                            Dims.url
                         )),
                         OperationId=tostring(coalesce(
                            column_ifexists('OperationId', ''),
                            column_ifexists('operation_Id', '')
                         )),
                         SessionId=tostring(coalesce(
                            column_ifexists('SessionId', ''),
                            column_ifexists('session_Id', '')
                         ))
                | top 500 by TimeGenerated desc
                | project Timestamp=TimeGenerated, EventName, UserDisplay, Page, OperationId, SessionId
            ";

        try
        {
            var response = await QueryApplicationInsightsAsync(query, CancellationToken.None);
            _logger.LogInformation("Recent page usage query status: {Status}", response.Value.Status);
            if (response.Value.Status != LogsQueryResultStatus.Success
                && response.Value.Status != LogsQueryResultStatus.PartialFailure)
            {
                return Result.Failure<IEnumerable<RecentPageUsageEventDto>>(
                    Error.Internal(response.Value.Error?.Message ?? "Page usage query failed."));
            }

            var rows = response.Value.Table?.Rows ?? [];
            var result = rows.Select(row => new RecentPageUsageEventDto(
                ParseDateTimeOffset(row["Timestamp"]),
                ParseStringValue(row["EventName"]) ?? "Unknown",
                ParseStringValue(row["UserDisplay"]),
                ParseStringValue(row["Page"]),
                ParseStringValue(row["OperationId"]),
                ParseStringValue(row["SessionId"])
            )).ToList();

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve recent page usage events.");
            return Result.Failure<IEnumerable<RecentPageUsageEventDto>>(
                Error.Internal($"Failed to retrieve recent page usage events. {ex.Message}"));
        }
    }

    public async Task<Result<RecentDiagnosticsDto>> GetMostRecentDiagnosticsAsync()
    {
        try
        {
            var recentErrorsTask = GetMostRecentApplicationInsightsErrorsAsync();
            var recentPageUsageTask = GetMostRecentPageUsageEventsAsync();
            var recentBreakingLogsTask = GetMostRecentBreakingLogsAsync();

            await Task.WhenAll(recentErrorsTask, recentPageUsageTask, recentBreakingLogsTask);

            var recentErrors = await recentErrorsTask;
            if (recentErrors.IsFailure && recentErrors.Error != null)
            {
                _logger.LogWarning("Failed to retrieve recent App Insights diagnostics for support dashboard. {ErrorCode}: {ErrorDescription}",
                    recentErrors.Error.Code,
                    recentErrors.Error.Description);
            }

            var recentPageUsage = await recentPageUsageTask;
            if (recentPageUsage.IsFailure && recentPageUsage.Error != null)
            {
                _logger.LogWarning("Failed to retrieve recent page-usage diagnostics for support dashboard. {ErrorCode}: {ErrorDescription}",
                    recentPageUsage.Error.Code,
                    recentPageUsage.Error.Description);
            }

            var recentBreakingLogs = await recentBreakingLogsTask;
            if (recentBreakingLogs.IsFailure && recentBreakingLogs.Error != null)
            {
                _logger.LogWarning("Failed to retrieve recent breaking client logs for support dashboard. {ErrorCode}: {ErrorDescription}",
                    recentBreakingLogs.Error.Code,
                    recentBreakingLogs.Error.Description);
            }

            var applicationInsightsErrors = recentErrors.IsSuccess
                ? recentErrors.Value?.ToList() ?? []
                : [];
            var pageUsageEvents = recentPageUsage.IsSuccess
                ? recentPageUsage.Value?.ToList() ?? []
                : [];
            var breakingClientLogs = recentBreakingLogs.IsSuccess
                ? recentBreakingLogs.Value?.ToList() ?? []
                : [];

            return new RecentDiagnosticsDto(
                applicationInsightsErrors,
                pageUsageEvents,
                breakingClientLogs
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to retrieve recent diagnostics.");
            return Result.Failure<RecentDiagnosticsDto>(
                Error.Internal($"Failed to retrieve recent diagnostics. {ex.Message}"));
        }
    }
}
