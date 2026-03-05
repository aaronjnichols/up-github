using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.Support.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Support.Services;

public interface ITrendingService
{
    Task<Result<IEnumerable<TrendingIssueDto>>> GetTrendingAsync();
    Task<Result<IEnumerable<RecentApplicationInsightsErrorDto>>> GetMostRecentApplicationInsightsErrorsAsync();
    Task<Result<IEnumerable<RecentPageUsageEventDto>>> GetMostRecentPageUsageEventsAsync();
    Task<Result<RecentDiagnosticsDto>> GetMostRecentDiagnosticsAsync();
    Task<Result<IEnumerable<RecentBreakingClientLogDto>>> GetMostRecentBreakingLogsAsync();
}
