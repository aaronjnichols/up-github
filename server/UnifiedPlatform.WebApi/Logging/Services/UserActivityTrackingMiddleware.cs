using System.Diagnostics;
using Microsoft.ApplicationInsights.DataContracts;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.Observatory.Services;

namespace UnifiedPlatform.WebApi.Logging.Services
{
    public class UserActivityTrackingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<UserActivityTrackingMiddleware> _logger;

        private static readonly HashSet<string> ExcludedPaths = new(StringComparer.OrdinalIgnoreCase)
        {
            "/health",
            "/openapi",
            "/notifications/inapp",
        };

        public UserActivityTrackingMiddleware(RequestDelegate next, ILogger<UserActivityTrackingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(
            HttpContext context,
            IApplicationInsightsService appInsightsService,
            IHostEnvironment environment,
            ICurrentUserService currentUserService,
            IObservatoryActivityService observatoryActivityService)
        {
            if (ShouldExcludePath(context.Request.Path))
            {
                await _next(context);
                return;
            }

            var trackWithApplicationInsights = !environment.IsDevelopment();
            var stopwatch = Stopwatch.StartNew();
            var username = currentUserService.GetCurrentUser();
            if (string.IsNullOrWhiteSpace(username))
                username = "Unauthenticated User";

            SetAuthenticatedUserContext(context, username);
            var route = context.Request.Path.Value ?? string.Empty;
            var httpMethod = context.Request.Method;

            try
            {
                if (trackWithApplicationInsights)
                {
                    await appInsightsService.TrackPageVisitAsync(username, route, httpMethod);
                }

                await _next(context);
                stopwatch.Stop();
                await SafeTrackObservatoryRequestAsync(
                    observatoryActivityService,
                    username,
                    route,
                    httpMethod);

                if (trackWithApplicationInsights)
                {
                    await appInsightsService.TrackPageDurationAsync(
                        username,
                        route,
                        stopwatch.ElapsedMilliseconds
                    );
                }
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                await SafeTrackObservatoryRequestAsync(
                    observatoryActivityService,
                    username,
                    route,
                    httpMethod);
                _logger.LogError(ex, "Error encountered in user activity tracking middleware");

                if (trackWithApplicationInsights)
                {
                    await appInsightsService.TrackErrorAsync(username, route, ex);
                }

                throw;
            }
        }

        private static bool ShouldExcludePath(PathString path)
        {
            return ExcludedPaths.Any(excluded => path.StartsWithSegments(excluded, StringComparison.OrdinalIgnoreCase));
        }

        private static void SetAuthenticatedUserContext(HttpContext context, string username)
        {
            var requestTelemetry = context.Features.Get<RequestTelemetry>()
                ?? (context.Items["Microsoft.ApplicationInsights.RequestTelemetry"] as RequestTelemetry);

            if (requestTelemetry == null)
                return;

            requestTelemetry.Context.User.AuthenticatedUserId = username;
            requestTelemetry.Context.User.Id = username;
            requestTelemetry.Properties["Username"] = username;
        }

        private async Task SafeTrackObservatoryRequestAsync(
            IObservatoryActivityService observatoryActivityService,
            string username,
            string route,
            string httpMethod)
        {
            try
            {
                await observatoryActivityService.TrackRequestAsync(username, route, httpMethod);
            }
            catch (Exception trackingException)
            {
                _logger.LogWarning(
                    trackingException,
                    "Unable to persist observatory activity for user {Username} and route {Route}",
                    username,
                    route);
            }
        }
    }
}
