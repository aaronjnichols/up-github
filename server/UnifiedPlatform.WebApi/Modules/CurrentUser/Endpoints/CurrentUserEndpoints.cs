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
            ICurrentUserService currentUserService)
        {
            var httpContext = httpContextAccessor.HttpContext;

            if (httpContext?.User?.Identity?.IsAuthenticated != true ||
                string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Error.Validation("Unable to determine current user").ToProblemResult();
            }

            var username = currentUserService.GetCurrentUser();

            return Results.Ok(new UserViewModel
            {
                Id = currentUserService.GetCurrentUserId(),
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
