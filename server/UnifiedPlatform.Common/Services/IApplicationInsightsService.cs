using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    public interface IApplicationInsightsService
    {
        /// <summary>
        /// Track visits to the provided route
        /// </summary>
        Task TrackPageVisitAsync(string username, string route, string httpMethod);

        /// <summary>
        /// Track endpoint usage
        /// </summary>
        Task TrackEndpointUsageAsync(string username, string route, string endpoint, string httpMethod, long durationMs);

        /// <summary>
        /// Track user activity
        /// </summary>
        Task TrackUserActivityAsync(UserActivity activity);

        /// <summary>
        /// Track time spent at route
        /// </summary>
        Task TrackPageDurationAsync(string username, string route, long durationMs);

        /// <summary>
        /// Track errors and exceptions
        /// </summary>
        Task TrackErrorAsync(string username, string route, Exception ex);

        /// <summary>
        /// Track telemetry pipeline health events
        /// </summary>
        Task TrackTelemetryHealthAsync(string eventName, IReadOnlyDictionary<string, string>? properties = null);
    }
}
