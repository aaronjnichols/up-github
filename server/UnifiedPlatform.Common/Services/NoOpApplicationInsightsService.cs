using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    public class NoOpApplicationInsightsService : IApplicationInsightsService
    {
        public Task TrackPageVisitAsync(string username, string route, string httpMethod)
        {
            return Task.CompletedTask;
        }

        public Task TrackEndpointUsageAsync(string username, string route, string endpoint, string httpMethod, long durationMs)
        {
            return Task.CompletedTask;
        }

        public Task TrackUserActivityAsync(UserActivity activity)
        {
            return Task.CompletedTask;
        }

        public Task TrackPageDurationAsync(string username, string route, long durationMs)
        {
            return Task.CompletedTask;
        }

        public Task TrackErrorAsync(string username, string route, Exception ex)
        {
            return Task.CompletedTask;
        }

        public Task TrackTelemetryHealthAsync(string eventName, IReadOnlyDictionary<string, string>? properties = null)
        {
            return Task.CompletedTask;
        }
    }
}
