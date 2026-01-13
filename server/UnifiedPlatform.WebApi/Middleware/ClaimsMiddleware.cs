using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.WebApi.Middleware;

public class ClaimsMiddleware
{
    private readonly RequestDelegate _next;
    public const string HttpContextClaimsKey = "UserClaims";

    public ClaimsMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, IClaimsService claimsService, ICurrentUserService currentUserService)
    {
        var currentUser = currentUserService.GetCurrentUser();

        if (!string.IsNullOrWhiteSpace(currentUser))
        {
            var claims = await claimsService.GetClaimsForUserAsync(currentUser);
            context.Items[HttpContextClaimsKey] = claims;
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
