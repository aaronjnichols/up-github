using System.Text.Json;
using Azure.Identity;
using Azure.Monitor.Query.Logs;
using Azure.Monitor.Query.Logs.Models;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.SupportSchema;

namespace UnifiedPlatform.WebApi.Modules.Support.Services;

public class TrendingAnalysisService : ITrendingAnalysisService
{
    private readonly UnifiedPlatformDataContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TrendingAnalysisService> _logger;
    private readonly LogsQueryClient _logsQueryClient;
    private const byte ArchivedArticleStatus = 1;
    private const int RetentionDays = 7;
    private const int RecentErrorsLimit = 10;
    private const string TrendingQuery = @"
                let timeRange = 7d;
                let exceptionBase = AppExceptions
                | where TimeGenerated > ago(timeRange)
                | project TimeGenerated, ErrorCode=tostring(coalesce(Type, ProblemId, 'UnknownException')),
                         OperationName=tostring(OperationName), ExceptionType=tostring(Type),
                         Message=tostring(OuterMessage), UserId=tostring(UserId);
                let requestBase = AppRequests
                | where TimeGenerated > ago(timeRange)
                | where Success == false
                | project TimeGenerated, ErrorCode=tostring(ResultCode),
                         OperationName=tostring(Name), ExceptionType='RequestFailure',
                         Message=tostring(Name), UserId=tostring(UserId);
                let combined = union exceptionBase, requestBase;
                let summary = combined
                | summarize Count=count(), AffectedUsers=dcount(UserId),
                          FirstSeen=min(TimeGenerated), LastSeen=max(TimeGenerated),
                          TopOperationName=arg_max(TimeGenerated, OperationName).OperationName,
                          TopExceptionType=arg_max(TimeGenerated, ExceptionType).ExceptionType
                          by ErrorCode;
                let recent = combined
                | sort by TimeGenerated desc
                | summarize RecentErrors=make_list(pack('timestamp', TimeGenerated, 'operationName', OperationName, 'exceptionType', ExceptionType, 'message', Message), 10)
                  by ErrorCode;
                summary
                | join kind=leftouter recent on ErrorCode
                | top 10 by Count desc
                | project ErrorCode, Count, AffectedUsers, FirstSeen, LastSeen, TopOperationName, TopExceptionType, RecentErrors
            ";

    public TrendingAnalysisService(
        UnifiedPlatformDataContext context,
        IConfiguration configuration,
        ILogger<TrendingAnalysisService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
        _logsQueryClient = CreateLogsQueryClient(configuration);
    }

    private static LogsQueryClient CreateLogsQueryClient(IConfiguration configuration)
    {
        var managedIdentityClientId = configuration["ApplicationInsights:ManagedIdentityClientId"];
        if (!string.IsNullOrWhiteSpace(managedIdentityClientId)
            && managedIdentityClientId.StartsWith("__", StringComparison.Ordinal)
            && managedIdentityClientId.EndsWith("__", StringComparison.Ordinal))
        {
            managedIdentityClientId = null;
        }

        var credential = string.IsNullOrWhiteSpace(managedIdentityClientId)
            ? new ManagedIdentityCredential()
            : new ManagedIdentityCredential(managedIdentityClientId);

        return new LogsQueryClient(credential);
    }

    private static long? TryParseDateTime(object? value)
    {
        if (value == null) return null;
        if (value is DateTimeOffset dto) return dto.ToUnixTimeMilliseconds();
        if (value is DateTime dt) return new DateTimeOffset(dt).ToUnixTimeMilliseconds();
        if (DateTimeOffset.TryParse(value.ToString(), out var parsed))
            return parsed.ToUnixTimeMilliseconds();
        return null;
    }

    private static string? SerializeRecentErrors(object? value)
    {
        if (value == null) return null;

        static string? NormalizeElement(JsonElement element)
        {
            if (element.ValueKind == JsonValueKind.Array)
                return element.GetRawText();

            if (element.ValueKind == JsonValueKind.String)
                return NormalizeJson(element.GetString());

            return null;
        }

        static string? NormalizeJson(string? json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                using var document = JsonDocument.Parse(json);
                return NormalizeElement(document.RootElement);
            }
            catch
            {
                return null;
            }
        }

        try
        {
            if (value is JsonElement jsonElement)
                return NormalizeElement(jsonElement);

            if (value is string text)
                return NormalizeJson(text);

            if (value is BinaryData binaryData)
            {
                var binaryText = binaryData.ToString();
                var normalizedFromBinaryData = NormalizeJson(binaryText);
                if (!string.IsNullOrWhiteSpace(normalizedFromBinaryData))
                    return normalizedFromBinaryData;
            }

            var normalizedFromStringValue = NormalizeJson(value.ToString());
            if (!string.IsNullOrWhiteSpace(normalizedFromStringValue))
                return normalizedFromStringValue;

            var serialized = JsonSerializer.Serialize(value);
            return NormalizeJson(serialized);
        }
        catch
        {
            return null;
        }
    }

    public async Task<TrendingAnalysisResult?> AnalyzeTrendingIssuesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Starting trending issues analysis");

            var workspaceId = _configuration["ApplicationInsights:WorkspaceId"];

            if (string.IsNullOrWhiteSpace(workspaceId))
            {
                _logger.LogWarning("Application Insights WorkspaceId is not configured. Add ApplicationInsights:WorkspaceId to appsettings.");
                return null;
            }

            if (!Guid.TryParse(workspaceId, out _))
            {
                _logger.LogWarning(
                    "Application Insights WorkspaceId must be the Log Analytics Workspace ID (GUID). Provided value '{WorkspaceId}' is not a GUID.",
                    workspaceId);
                return null;
            }

            var trendingIssues = await QueryApplicationInsightsWorkspaceAsync(workspaceId, cancellationToken);

            if (!trendingIssues.Any())
            {
                _logger.LogWarning("No trending issues found from Application Insights");
                return new TrendingAnalysisResult(0, 0, 0, DateTimeOffset.UtcNow);
            }

            var capturedAt = DateTimeOffset.UtcNow;
            var capturedAtMs = capturedAt.ToUnixTimeMilliseconds();

            // Delete old snapshots (older than 7 days)
            var retentionCutoff = DateTimeOffset.UtcNow.AddDays(-RetentionDays).ToUnixTimeMilliseconds();
            var deletedCount = await _context.TrendingIssueSnapshots
                .Where(s => s.CapturedAt < retentionCutoff)
                .ExecuteDeleteAsync(cancellationToken);

            if (deletedCount > 0)
            {
                _logger.LogInformation("Deleted {Count} old trending snapshots", deletedCount);
            }

            // Preload previous snapshot counts for trend direction
            var previousSnapshots = await _context.TrendingIssueSnapshots
                .GroupBy(s => s.ErrorCode)
                .Select(g => new
                {
                    ErrorCode = g.Key,
                    LastCount = g.OrderByDescending(x => x.CapturedAt).Select(x => x.Count).FirstOrDefault()
                })
                .ToDictionaryAsync(x => x.ErrorCode, x => (int?)x.LastCount, cancellationToken);

            // Create new snapshots
            var snapshotsCreated = 0;
            foreach (var issue in trendingIssues)
            {
                // Check if error code mapping exists
                var mapping = await _context.ErrorCodeMappings
                    .FirstOrDefaultAsync(
                        m => m.ErrorCode == issue.ErrorCode
                             && m.IsActive
                             && m.Article.Status != ArchivedArticleStatus,
                        cancellationToken);

                var previousCount = previousSnapshots.GetValueOrDefault(issue.ErrorCode);
                var deltaCount = previousCount.HasValue ? issue.Count - previousCount.Value : (int?)null;
                var percentChange = previousCount.HasValue && previousCount.Value > 0
                    ? Math.Round(((decimal)deltaCount!.Value / previousCount.Value) * 100m, 2)
                    : (decimal?)null;

                var title = !string.IsNullOrWhiteSpace(mapping?.Description)
                    ? mapping!.Description
                    : issue.ErrorCode;
                var summaryParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(issue.TopExceptionType))
                    summaryParts.Add(issue.TopExceptionType!);
                if (!string.IsNullOrWhiteSpace(issue.TopOperationName))
                    summaryParts.Add($"in {issue.TopOperationName}");
                var summary = summaryParts.Count > 0 ? string.Join(" ", summaryParts) : null;

                var recentErrorsJson = issue.RecentErrorsJson;

                _context.TrendingIssueSnapshots.Add(new TrendingIssueSnapshot
                {
                    CapturedAt = capturedAtMs,
                    ErrorCode = issue.ErrorCode,
                    DisplayText = mapping?.Description ?? issue.ErrorCode,
                    Title = title,
                    Summary = summary,
                    Count = issue.Count,
                    AffectedUsers = issue.AffectedUsers,
                    FirstSeen = issue.FirstSeen,
                    LastSeen = issue.LastSeen,
                    TopOperationName = issue.TopOperationName,
                    TopExceptionType = issue.TopExceptionType,
                    DeltaCount = deltaCount,
                    PercentChange = percentChange,
                    RecentErrorsJson = recentErrorsJson,
                    HasArticle = mapping != null,
                    ArticleId = mapping?.ArticleId
                });
                snapshotsCreated++;
            }

            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Trending analysis complete: {IssuesFound} issues found, {SnapshotsCreated} snapshots created, {Deleted} old snapshots deleted",
                trendingIssues.Count, snapshotsCreated, deletedCount);

            return new TrendingAnalysisResult(
                trendingIssues.Count,
                snapshotsCreated,
                deletedCount,
                capturedAt
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to analyze trending issues");
            return null;
        }
    }

    private async Task<List<TrendingIssueData>> QueryApplicationInsightsWorkspaceAsync(
        string workspaceId,
        CancellationToken ct)
    {
        try
        {
            _logger.LogInformation("Querying Application Insights with WorkspaceId: {WorkspaceId}", workspaceId);

            var query = TrendingQuery;

            _logger.LogInformation("Executing KQL query against Application Insights (workspace)");

            var response = await _logsQueryClient.QueryWorkspaceAsync(
                workspaceId,
                query,
                new LogsQueryTimeRange(TimeSpan.FromDays(7)),
                cancellationToken: ct);

            return ParseQueryResults(response.Value);
        }
        catch (Azure.RequestFailedException ex)
        {
            _logger.LogError(ex, "Azure request failed when querying Application Insights (workspace). Status: {Status}, ErrorCode: {Code}",
                ex.Status, ex.ErrorCode);
            _logger.LogError("Error details: {Message}", ex.Message);
            return new List<TrendingIssueData>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to query Application Insights (workspace)");
            _logger.LogError("Exception type: {Type}, Message: {Message}", ex.GetType().Name, ex.Message);
            return new List<TrendingIssueData>();
        }
    }

    private List<TrendingIssueData> ParseQueryResults(LogsQueryResult response)
    {
        var results = new List<TrendingIssueData>();

        _logger.LogInformation("Query response status: {Status}", response.Status);

        if (response.Status == LogsQueryResultStatus.Success)
        {
            var table = response.Table;
            _logger.LogInformation("Query returned {RowCount} rows with {ColumnCount} columns",
                table.Rows.Count, table.Columns.Count);

            var columnNames = string.Join(", ", table.Columns.Select(c => c.Name));
            _logger.LogInformation("Column names: {Columns}", columnNames);

            foreach (var row in table.Rows)
            {
                var errorCode = row["ErrorCode"]?.ToString() ?? "Unknown";
                var count = Convert.ToInt32(row["Count"]);
                var affectedUsers = Convert.ToInt32(row["AffectedUsers"]);
                var firstSeen = TryParseDateTime(row["FirstSeen"]);
                var lastSeen = TryParseDateTime(row["LastSeen"]);
                var topOperationName = row["TopOperationName"]?.ToString();
                var topExceptionType = row["TopExceptionType"]?.ToString();
                var recentErrorsValue = row["RecentErrors"];
                var recentErrorsJson = SerializeRecentErrors(recentErrorsValue);

                if (recentErrorsValue != null && string.IsNullOrWhiteSpace(recentErrorsJson))
                {
                    _logger.LogWarning("Unable to normalize RecentErrors for {ErrorCode}. Runtime type: {Type}",
                        errorCode,
                        recentErrorsValue.GetType().FullName ?? "Unknown");
                }

                _logger.LogDebug("Found trending issue: {ErrorCode} - {Count} occurrences, {Users} users",
                    errorCode, count, affectedUsers);

                results.Add(new TrendingIssueData
                {
                    ErrorCode = errorCode,
                    Count = count,
                    AffectedUsers = affectedUsers,
                    FirstSeen = firstSeen,
                    LastSeen = lastSeen,
                    TopOperationName = topOperationName,
                    TopExceptionType = topExceptionType,
                    RecentErrorsJson = recentErrorsJson
                });
            }

            _logger.LogInformation("Retrieved {Count} trending issues from Application Insights", results.Count);
        }
        else if (response.Status == LogsQueryResultStatus.PartialFailure)
        {
            _logger.LogWarning("Application Insights query returned partial failure. Error: {Error}",
                response.Error?.Message ?? "Unknown error");

            if (response.Table != null)
            {
                foreach (var row in response.Table.Rows)
                {
                    var recentErrorsValue = row["RecentErrors"];
                    var recentErrorsJson = SerializeRecentErrors(recentErrorsValue);

                    if (recentErrorsValue != null && string.IsNullOrWhiteSpace(recentErrorsJson))
                    {
                        _logger.LogWarning("Unable to normalize RecentErrors for {ErrorCode}. Runtime type: {Type}",
                            row["ErrorCode"]?.ToString() ?? "Unknown",
                            recentErrorsValue.GetType().FullName ?? "Unknown");
                    }

                    results.Add(new TrendingIssueData
                    {
                        ErrorCode = row["ErrorCode"]?.ToString() ?? "Unknown",
                        Count = Convert.ToInt32(row["Count"]),
                        AffectedUsers = Convert.ToInt32(row["AffectedUsers"]),
                        FirstSeen = TryParseDateTime(row["FirstSeen"]),
                        LastSeen = TryParseDateTime(row["LastSeen"]),
                        TopOperationName = row["TopOperationName"]?.ToString(),
                        TopExceptionType = row["TopExceptionType"]?.ToString(),
                        RecentErrorsJson = recentErrorsJson
                    });
                }
            }
        }
        else
        {
            _logger.LogWarning("Application Insights query did not return success status: {Status}. Error: {Error}",
                response.Status,
                response.Error?.Message ?? "No error details");
        }

        return results;
    }

    private class TrendingIssueData
    {
        public string ErrorCode { get; set; } = null!;
        public int Count { get; set; }
        public int AffectedUsers { get; set; }
        public long? FirstSeen { get; set; }
        public long? LastSeen { get; set; }
        public string? TopOperationName { get; set; }
        public string? TopExceptionType { get; set; }
        public string? RecentErrorsJson { get; set; }
    }
}
