using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.WebApi.Middleware;

public class ClaimsMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ClaimsMiddleware> _logger;
    public const string HttpContextClaimsKey = "UserClaims";

    public ClaimsMiddleware(RequestDelegate next, ILogger<ClaimsMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IClaimsService claimsService, ICurrentUserService currentUserService)
    {
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            var currentUser = currentUserService.GetCurrentUser();

            if (!string.IsNullOrWhiteSpace(currentUser))
            {
                try
                {
                    var claims = await claimsService.GetClaimsForUserAsync(currentUser);
                    context.Items[HttpContextClaimsKey] = claims;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Claims lookup failed for authenticated user. TraceId={TraceId}, User={User}, AuthType={AuthType}, Method={Method}, Path={Path}",
                        context.TraceIdentifier,
                        currentUser,
                        context.User.Identity?.AuthenticationType ?? "Unknown",
                        context.Request.Method,
                        context.Request.Path.Value ?? string.Empty
                    );
                    throw;
                }
            }
        }

        await _next(context);
    }
}

public static class ClaimsMiddlewareExtensions
{
    public static IApplicationBuilder UseClaimsMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<ClaimsMiddleware>();
    }
}
