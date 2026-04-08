using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.CurrentUser.Services;
using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser
{
    public static class CurrentUserEndpoints
    {
        public static void AddCurrentUserEndpoints(this WebApplication app)
        {
            app.MapGet("/users/current", GetCurrentUser)
                .WithName("GetCurrentUser")
                .Produces<UserViewModel>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest);

            app.MapGet("/users/current/nav", GetCurrentUserNav)
                .WithName("GetCurrentUserNav")
                .Produces<UserNavViewModel>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest);
        }

        public static async Task<IResult> GetCurrentUser(
            IHttpContextAccessor httpContextAccessor,
            IClaimsService claimsService,
            ICurrentUserService currentUserService,
            IUserService userService,
            ILogger<Module> logger)
        {
            var httpContext = httpContextAccessor.HttpContext;

            if (httpContext?.User?.Identity?.IsAuthenticated != true ||
                string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Error.Validation("Unable to determine current user").ToProblemResult();
            }

            var username = currentUserService.GetCurrentUser();
            var userId = currentUserService.GetCurrentUserId();
            if (string.IsNullOrWhiteSpace(userId)
                || string.Equals(userId, username, StringComparison.OrdinalIgnoreCase)
                || string.Equals(userId, currentUserService.UnknownUserName, StringComparison.OrdinalIgnoreCase))
            {
                userId = string.Empty;
                const int maxGraphUserIdRetries = 2;
                for (var attempt = 0; attempt <= maxGraphUserIdRetries; attempt++)
                {
                    try
                    {
                        var resolvedGraphUserId = await userService.GetUserIdAsync(username);
                        if (!string.IsNullOrWhiteSpace(resolvedGraphUserId))
                        {
                            userId = resolvedGraphUserId;
                            break;
                        }

                        logger.LogWarning(
                            "Graph user id lookup returned empty for {Username} on attempt {AttemptNumber}/{AttemptTotal}.",
                            username,
                            attempt + 1,
                            maxGraphUserIdRetries + 1);
                        break;
                    }
                    catch (Exception ex)
                    {
                        var hasRetryRemaining = attempt < maxGraphUserIdRetries;
                        logger.LogWarning(
                            ex,
                            hasRetryRemaining
                                ? "Graph user id lookup failed for {Username} on attempt {AttemptNumber}/{AttemptTotal}; retrying."
                                : "Graph user id lookup failed for {Username} on final attempt {AttemptNumber}/{AttemptTotal}; returning empty id.",
                            username,
                            attempt + 1,
                            maxGraphUserIdRetries + 1);
                        if (!hasRetryRemaining)
                        {
                            break;
                        }
                    }
                }
            }

            return Results.Ok(new UserViewModel
            {
                Id = userId,
                Name = username,
                Claims = await claimsService.GetClaimsForUserAsync(username)
            });
        }

        public static async Task<IResult> GetCurrentUserNav(
            HttpContext httpContext,
            INavigationMenuService navigationMenuService)
        {
            if (httpContext.User?.Identity?.IsAuthenticated != true ||
                string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Error.Validation("Unable to determine current user").ToProblemResult();
            }

            return Results.Ok(new UserNavViewModel
            {
                NavItems = await navigationMenuService.GetUserNavItemsAsync()
            });
        }
    }
}
