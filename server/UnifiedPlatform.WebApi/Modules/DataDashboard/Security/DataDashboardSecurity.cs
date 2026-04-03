using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.WebApi.Middleware;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Security;

public static class DataDashboardSecurity
{
    public const string AdminClaim = "ESGDASHBOARD_ADMIN";

    public static bool IsAdmin(HttpContext? context)
    {
        if (context?.Items.TryGetValue(ClaimsMiddleware.HttpContextClaimsKey, out var claimsValue) != true)
        {
            return false;
        }

        if (claimsValue is not IEnumerable<string> claims)
        {
            return false;
        }

        return claims.Any(c => c.Equals(AdminClaim, StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsAdmin(IHttpContextAccessor httpContextAccessor)
        => IsAdmin(httpContextAccessor.HttpContext);

    public static bool IsAdmin(AuthorizationHandlerContext context)
        => context.Resource is HttpContext httpContext && IsAdmin(httpContext);

    public static RouteHandlerBuilder RequireAdmin(this RouteHandlerBuilder builder)
        => builder.RequireAuthorization(DataDashboardAuthorizationPolicies.DataDashboardAdminVerification);
}
