using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;
using UnifiedPlatform.Common.Models;

namespace UnifiedPlatform.Common.Services
{
    public class ApplicationInsightsService : IApplicationInsightsService
    {
        private readonly TelemetryClient _telemetryClient;

        public ApplicationInsightsService(TelemetryClient telemetryClient)
        {
            _telemetryClient = telemetryClient;
        }

        /// <inheritdoc />
        public Task TrackPageVisitAsync(string username, string route, string httpMethod)
        {
            var properties = new Dictionary<string, string>
            {
                { "Username", username },
                { "Route", route },
                { "HttpMethod", httpMethod }
            };

            _telemetryClient.TrackEvent("PageLoad", properties);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task TrackPageDurationAsync(string username, string route, long durationMs)
        {
            var properties = new Dictionary<string, string>
            {
                { "Username", username },
                { "Route", route }
            };

            _telemetryClient.TrackEvent("PageLeave", properties);
            _telemetryClient.TrackMetric("DurationMilliseconds", durationMs, properties);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task TrackEndpointUsageAsync(string username, string route, string endpoint, string httpMethod, long durationMs)
        {
            var properties = new Dictionary<string, string>
            {
                { "Username", username },
                { "Route", route },
                { "Endpoint", endpoint },
                { "HttpMethod", httpMethod }
            };

            _telemetryClient.TrackEvent("EndpointUsage", properties);
            _telemetryClient.TrackMetric("DurationMilliseconds", durationMs, properties);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task TrackErrorAsync(string username, string route, Exception ex)
        {
            var properties = new Dictionary<string, string>
            {
                { "Username", username },
                { "Route", route },
                { "ExceptionType", ex.GetType().Name }
            };

            _telemetryClient.TrackException(ex, properties);
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task TrackTelemetryHealthAsync(string eventName, IReadOnlyDictionary<string, string>? properties = null)
        {
            _telemetryClient.TrackEvent(eventName, properties == null ? null : new Dictionary<string, string>(properties));
            return Task.CompletedTask;
        }

        /// <inheritdoc />
        public Task TrackUserActivityAsync(UserActivity activity)
        {
            var properties = new Dictionary<string, string>
            {
                { "Username", activity.Username },
                { "Route", activity.Route },
                { "HttpMethod", activity.HttpMethod },
                { "Feature", activity.Feature ?? "" },
                { "Endpoint", activity.Endpoint ?? "" },
                { "StatusCode", activity.StatusCode?.ToString() ?? "" }
            };

            if (activity.CustomProperties != null)
            {
                foreach (var prop in activity.CustomProperties)
                {
                    properties[prop.Key] = prop.Value;
                }
            }

            _telemetryClient.TrackEvent("UserActivity", properties);
            _telemetryClient.TrackMetric("DurationMilliseconds", activity.DurationMilliseconds, properties);

            if (!string.IsNullOrEmpty(activity.ErrorMessage))
            {
                _telemetryClient.TrackTrace($"Error: {activity.ErrorMessage}", SeverityLevel.Error);
            }

            return Task.CompletedTask;
        }
    }
}
