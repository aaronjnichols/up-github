using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.WebApi.Extensions
{
    public static class ApplicationInsightsExtensions
    {
        public static async Task TrackEndpointAsync(
            this IApplicationInsightsService appInsightsService,
            ICurrentUserService currentUserService,
            HttpContext context,
            string feature,
            string endpoint,
            long durationMs)
        {
            var username = currentUserService.GetCurrentUser() ?? "Unauthenticated user";
            var route = context.Request.Path.Value ?? string.Empty;
            var httpMethod = context.Request.Method;

            await appInsightsService.TrackEndpointUsageAsync(username, route, endpoint, httpMethod, durationMs);
        }

        public static async Task TrackUserActivityAsync(
            this IApplicationInsightsService appInsightsService,
            ICurrentUserService currentUserService,
            HttpContext context,
            string feature,
            string endpoint,
            long durationMs,
            int? statusCode = null,
            string? errorMessage = null,
            Dictionary<string, string>? customProperties = null)
        {
            var username = currentUserService.GetCurrentUser() ?? "Unauthenticated user";
            var route = context.Request.Path.Value ?? string.Empty;
            var httpMethod = context.Request.Method;

            var activity = new UserActivity
            {
                Username = username,
                Route = route,
                HttpMethod = httpMethod,
                Feature = feature,
                Endpoint = endpoint,
                DurationMilliseconds = durationMs,
                StatusCode = statusCode ?? context.Response.StatusCode,
                ErrorMessage = errorMessage,
                CustomProperties = customProperties
            };

            await appInsightsService.TrackUserActivityAsync(activity);
        }
    }
}
