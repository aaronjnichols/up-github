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
    private const byte ArchivedArticleStatus = 1;
    private const int RetentionDays = 7;
    private const int RecentErrorsLimit = 10;
    private const int MaxErrorCodeLength = 100;
    private const int MaxDisplayTextLength = 200;
    private const int MaxSummaryLength = 500;
    private const int MaxOperationOrTypeLength = 200;

    private readonly UnifiedPlatformDataContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<TrendingAnalysisService> _logger;
    private readonly LogsQueryClient _logsQueryClient;
    private const string TrendingQuery = @"
                let timeRange = 7d;
                let genericErrorCodes = dynamic(['UnknownException', 'RequestFailure', '0', '408', '429', '500', '502', '503', '504']);
                let sanitizeContext = (value:string) { tostring(substring(replace_regex(trim(' ', coalesce(value, 'unknown')), '[^A-Za-z0-9._/-]', '_'), 0, 60)) };
                let exceptionBase = AppExceptions
                | where TimeGenerated > ago(timeRange)
                | extend Dims=coalesce(
                            column_ifexists('Properties', dynamic({})),
                            column_ifexists('CustomDimensions', dynamic({}))
                         )
                | extend BaseErrorCode=tostring(coalesce(ProblemId, Type, 'UnknownException')),
                         OperationName=tostring(coalesce(column_ifexists('OperationName', ''), column_ifexists('operation_Name', ''))),
                         ExceptionType=tostring(Type),
                         Message=tostring(OuterMessage),
                         UserId=tostring(coalesce(column_ifexists('UserId', ''), column_ifexists('user_Id', ''))),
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
                         ContextKey=sanitizeContext(coalesce(OperationName, NormalizedRoute, Feature, 'unknown'))
                | extend ErrorCode=tostring(iff(set_has_element(genericErrorCodes, BaseErrorCode), strcat(BaseErrorCode, '|', ContextKey), BaseErrorCode))
                | project TimeGenerated, BaseErrorCode, ErrorCode, OperationName, ExceptionType, Message, UserId, NormalizedRoute, Feature;
                let requestBase = AppRequests
                | where TimeGenerated > ago(timeRange)
                | where Success == false
                | extend Dims=coalesce(
                            column_ifexists('Properties', dynamic({})),
                            column_ifexists('CustomDimensions', dynamic({}))
                         )
                | extend BaseErrorCode=tostring(coalesce(ResultCode, 'RequestFailure')),
                         OperationName=tostring(coalesce(Name, 'RequestFailure')),
                         ExceptionType='RequestFailure',
                         Message=tostring(Name),
                         UserId=tostring(coalesce(column_ifexists('UserId', ''), column_ifexists('user_Id', ''))),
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
                         ContextKey=sanitizeContext(coalesce(OperationName, NormalizedRoute, Feature, 'unknown'))
                | extend ErrorCode=tostring(iff(set_has_element(genericErrorCodes, BaseErrorCode), strcat(BaseErrorCode, '|', ContextKey), BaseErrorCode))
                | project TimeGenerated, BaseErrorCode, ErrorCode, OperationName, ExceptionType, Message, UserId, NormalizedRoute, Feature;
                let combined = union exceptionBase, requestBase;
                let summary = combined
                | summarize Count=count(), AffectedUsers=dcount(UserId),
                          FirstSeen=min(TimeGenerated), LastSeen=max(TimeGenerated),
                          TopOperationName=arg_max(TimeGenerated, OperationName).OperationName,
                          TopExceptionType=arg_max(TimeGenerated, ExceptionType).ExceptionType,
                          TopNormalizedRoute=arg_max(TimeGenerated, NormalizedRoute).NormalizedRoute,
                          TopFeature=arg_max(TimeGenerated, Feature).Feature
                          by ErrorCode, BaseErrorCode;
                let recent = combined
                | sort by TimeGenerated desc
                | summarize RecentErrors=make_list(pack('timestamp', TimeGenerated, 'operationName', OperationName, 'exceptionType', ExceptionType, 'message', Message), 10)
                  by ErrorCode;
                summary
                | join kind=leftouter recent on ErrorCode
                | top 10 by Count desc
                | project ErrorCode, BaseErrorCode, Count, AffectedUsers, FirstSeen, LastSeen, TopOperationName, TopExceptionType, TopNormalizedRoute, TopFeature, RecentErrors
            ";

    public TrendingAnalysisService(
        UnifiedPlatformDataContext context,
        IConfiguration configuration,
        ILogger<TrendingAnalysisService> logger)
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

    private static long? TryParseDateTime(object? value)
    {
        if (value == null) return null;
        if (value is DateTimeOffset dto) return dto.ToUnixTimeMilliseconds();
        if (value is DateTime dt) return new DateTimeOffset(dt).ToUnixTimeMilliseconds();
        if (DateTimeOffset.TryParse(value.ToString(), out var parsed))
            return parsed.ToUnixTimeMilliseconds();
        return null;
    }

    private static string NormalizeErrorCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "Unknown";

        var normalized = value.Trim();
        return normalized.Length > MaxErrorCodeLength ? normalized[..MaxErrorCodeLength] : normalized;
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = value.Trim();
        return normalized.Length > maxLength ? normalized[..maxLength] : normalized;
    }

    private static string ResolveDisplayText(TrendingIssueData issue)
    {
        var scopedErrorCode = NormalizeErrorCode(issue.ErrorCode);
        var baseErrorCode = NormalizeErrorCode(issue.BaseErrorCode);
        if (scopedErrorCode.Equals(baseErrorCode, StringComparison.OrdinalIgnoreCase))
            return baseErrorCode;

        var scopedContext = Truncate(issue.TopOperationName ?? issue.TopNormalizedRoute ?? issue.TopFeature, 80);
        if (string.IsNullOrWhiteSpace(scopedContext))
            return baseErrorCode;

        return $"{baseErrorCode} ({scopedContext})";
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

            var mappingCodes = trendingIssues
                .SelectMany(issue =>
                {
                    var issueCode = NormalizeErrorCode(issue.ErrorCode);
                    var baseIssueCode = NormalizeErrorCode(issue.BaseErrorCode);
                    return issueCode.Equals(baseIssueCode, StringComparison.OrdinalIgnoreCase)
                        ? new[] { issueCode }
                        : new[] { issueCode, baseIssueCode };
                })
                .Distinct()
                .ToList();
            var mappings = await _context.ErrorCodeMappings
                .Where(m =>
                    mappingCodes.Contains(m.ErrorCode)
                    && m.IsActive
                    && m.Article.Status != ArchivedArticleStatus)
                .Include(m => m.Article)
                .ToListAsync(cancellationToken);
            var mappingsByErrorCode = mappings
                .GroupBy(mapping => mapping.ErrorCode)
                .ToDictionary(group => group.Key, group => group.ToList());

            // Create new snapshots
            var snapshotsCreated = 0;
            foreach (var issue in trendingIssues)
            {
                var errorCode = NormalizeErrorCode(issue.ErrorCode);
                var baseErrorCode = NormalizeErrorCode(issue.BaseErrorCode);
                var issueMappings = mappingsByErrorCode.GetValueOrDefault(errorCode) ?? [];
                if (issueMappings.Count == 0 && !errorCode.Equals(baseErrorCode, StringComparison.OrdinalIgnoreCase))
                {
                    issueMappings = mappingsByErrorCode.GetValueOrDefault(baseErrorCode) ?? [];
                }

                var mapping = issueMappings.FirstOrDefault();
                var previousCount = previousSnapshots.GetValueOrDefault(errorCode);
                var deltaCount = previousCount.HasValue ? issue.Count - previousCount.Value : (int?)null;
                var percentChange = previousCount.HasValue && previousCount.Value > 0
                    ? Math.Round(((decimal)deltaCount!.Value / previousCount.Value) * 100m, 2)
                    : (decimal?)null;

                var fallbackDisplayText = ResolveDisplayText(issue);
                var title = Truncate(
                        !string.IsNullOrWhiteSpace(mapping?.Description)
                            ? mapping!.Description
                            : fallbackDisplayText,
                        MaxDisplayTextLength)
                    ?? NormalizeErrorCode(errorCode);
                var summaryParts = new List<string>();
                if (!string.IsNullOrWhiteSpace(issue.TopExceptionType))
                    summaryParts.Add(issue.TopExceptionType!);
                if (!string.IsNullOrWhiteSpace(issue.TopOperationName))
                    summaryParts.Add($"in {issue.TopOperationName}");
                if (!string.IsNullOrWhiteSpace(issue.TopNormalizedRoute))
                    summaryParts.Add($"route {issue.TopNormalizedRoute}");
                if (!string.IsNullOrWhiteSpace(issue.TopFeature))
                    summaryParts.Add($"feature {issue.TopFeature}");
                var summary = summaryParts.Count > 0 ? string.Join(" ", summaryParts) : null;

                var recentErrorsJson = issue.RecentErrorsJson;

                _context.TrendingIssueSnapshots.Add(new TrendingIssueSnapshot
                {
                    CapturedAt = capturedAtMs,
                    ErrorCode = errorCode,
                    DisplayText = Truncate(mapping?.Description ?? fallbackDisplayText, MaxDisplayTextLength) ?? errorCode,
                    Title = title,
                    Summary = Truncate(summary, MaxSummaryLength),
                    Count = issue.Count,
                    AffectedUsers = issue.AffectedUsers,
                    FirstSeen = issue.FirstSeen,
                    LastSeen = issue.LastSeen,
                    TopOperationName = Truncate(issue.TopOperationName, MaxOperationOrTypeLength),
                    TopExceptionType = Truncate(issue.TopExceptionType, MaxOperationOrTypeLength),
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
                var errorCode = NormalizeErrorCode(row["ErrorCode"]?.ToString());
                var baseErrorCode = NormalizeErrorCode(row["BaseErrorCode"]?.ToString());
                var count = Convert.ToInt32(row["Count"]);
                var affectedUsers = Convert.ToInt32(row["AffectedUsers"]);
                var firstSeen = TryParseDateTime(row["FirstSeen"]);
                var lastSeen = TryParseDateTime(row["LastSeen"]);
                var topOperationName = row["TopOperationName"]?.ToString();
                var topExceptionType = row["TopExceptionType"]?.ToString();
                var topNormalizedRoute = row["TopNormalizedRoute"]?.ToString();
                var topFeature = row["TopFeature"]?.ToString();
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
                    BaseErrorCode = baseErrorCode,
                    Count = count,
                    AffectedUsers = affectedUsers,
                    FirstSeen = firstSeen,
                    LastSeen = lastSeen,
                    TopOperationName = topOperationName,
                    TopExceptionType = topExceptionType,
                    TopNormalizedRoute = topNormalizedRoute,
                    TopFeature = topFeature,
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
                        ErrorCode = NormalizeErrorCode(row["ErrorCode"]?.ToString()),
                        BaseErrorCode = NormalizeErrorCode(row["BaseErrorCode"]?.ToString()),
                        Count = Convert.ToInt32(row["Count"]),
                        AffectedUsers = Convert.ToInt32(row["AffectedUsers"]),
                        FirstSeen = TryParseDateTime(row["FirstSeen"]),
                        LastSeen = TryParseDateTime(row["LastSeen"]),
                        TopOperationName = row["TopOperationName"]?.ToString(),
                        TopExceptionType = row["TopExceptionType"]?.ToString(),
                        TopNormalizedRoute = row["TopNormalizedRoute"]?.ToString(),
                        TopFeature = row["TopFeature"]?.ToString(),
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
        public string BaseErrorCode { get; set; } = null!;
        public int Count { get; set; }
        public int AffectedUsers { get; set; }
        public long? FirstSeen { get; set; }
        public long? LastSeen { get; set; }
        public string? TopOperationName { get; set; }
        public string? TopExceptionType { get; set; }
        public string? TopNormalizedRoute { get; set; }
        public string? TopFeature { get; set; }
        public string? RecentErrorsJson { get; set; }
    }
}
