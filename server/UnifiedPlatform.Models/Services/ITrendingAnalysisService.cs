namespace UnifiedPlatform.Models.Services;

public interface ITrendingAnalysisService
{
    /// <summary>
    /// Analyzes Application Insights data and updates trending issue snapshots.
    /// Can be called on-demand or by the scheduled worker.
    /// </summary>
    /// <returns>Result with analysis statistics, or null if failed</returns>
    Task<TrendingAnalysisResult?> AnalyzeTrendingIssuesAsync(CancellationToken cancellationToken = default);
}

public record TrendingAnalysisResult(
    int IssuesFound,
    int SnapshotsCreated,
    int OldSnapshotsDeleted,
    DateTimeOffset CapturedAt
);

