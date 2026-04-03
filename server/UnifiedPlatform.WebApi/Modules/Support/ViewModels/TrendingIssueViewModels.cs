namespace UnifiedPlatform.WebApi.Modules.Support.ViewModels;

public record TrendingIssueRecentErrorDto(
    DateTimeOffset Timestamp,
    string? OperationName,
    string? ExceptionType,
    string? Message
);

public record TrendingIssueLinkedArticleDto(
    int Id,
    string Title,
    string Slug
);

public record RecentApplicationInsightsErrorDto(
    DateTimeOffset Timestamp,
    string Source,
    string? ErrorCode,
    string? OperationName,
    string? NormalizedRoute,
    string? Feature,
    string? TraceId,
    string? RequestId,
    string? ExceptionType,
    string? Message,
    string? UserDisplay
);

public record RecentBreakingClientLogDto(
    int Id,
    long TimestampUtc,
    string LogLevel,
    string LogMessage,
    string? Source,
    string? Category,
    string? NormalizedRoute,
    string? OperationName,
    string? Feature,
    string? TraceId,
    string? RequestId,
    string? RequestIdSource,
    string? ErrorCode,
    string? UserId,
    string? UserName
);

public record RecentPageUsageEventDto(
    DateTimeOffset Timestamp,
    string EventName,
    string? UserDisplay,
    string? Page,
    string? OperationId,
    string? SessionId
);

public record RecentDiagnosticsDto(
    IReadOnlyList<RecentApplicationInsightsErrorDto> ApplicationInsightsErrors,
    IReadOnlyList<RecentPageUsageEventDto> PageUsageEvents,
    IReadOnlyList<RecentBreakingClientLogDto> BreakingClientLogs
);

public record TrendingIssueDto(
    string ErrorCode,
    string DisplayText,
    string Title,
    string? Summary,
    int Count,
    int? AffectedUsers,
    long? FirstSeen,
    long? LastSeen,
    string? TopOperationName,
    string? TopExceptionType,
    int? DeltaCount,
    decimal? PercentChange,
    IReadOnlyList<TrendingIssueRecentErrorDto> RecentErrors,
    bool HasArticle,
    int? ArticleId,
    string? ArticleTitle,
    string? ArticleSlug,
    IReadOnlyList<TrendingIssueLinkedArticleDto> LinkedArticles
);
