using System.Diagnostics;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;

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
        };

        public UserActivityTrackingMiddleware(RequestDelegate next, ILogger<UserActivityTrackingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context, IApplicationInsightsService appInsightsService, IHostEnvironment environment, ICurrentUserService currentUserService)
        {
            if (environment.IsDevelopment())
            {
                await _next(context);
                return;
            }

            if (ShouldExcludePath(context.Request.Path))
            {
                await _next(context);
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            var username = currentUserService.GetCurrentUser() ?? "Unauthenticated user";
            var route = context.Request.Path.Value ?? string.Empty;
            var httpMethod = context.Request.Method;

            try
            {
                await appInsightsService.TrackPageVisitAsync(username, route, httpMethod);

                await _next(context);
                stopwatch.Stop();

                await appInsightsService.TrackPageDurationAsync(
                    username,
                    route,
                    stopwatch.ElapsedMilliseconds
                );
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                _logger.LogError(ex, "Error encountered in user activity tracking middleware");
                await appInsightsService.TrackErrorAsync(username, route, ex);
                throw;
            }
        }

        private static bool ShouldExcludePath(PathString path)
        {
            return ExcludedPaths.Any(excluded => path.StartsWithSegments(excluded, StringComparison.OrdinalIgnoreCase));
        }
    }
}
