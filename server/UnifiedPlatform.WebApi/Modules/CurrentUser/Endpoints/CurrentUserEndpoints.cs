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

        public static IResult GetCurrentUser(IHttpContextAccessor httpContextAccessor, IEnumerable<IModule> modules)
        {
            var httpContext = httpContextAccessor.HttpContext;

            if (httpContext is null || httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Results.BadRequest("Unable to determine current user");
            }

            return Results.Ok(new UserViewModel
            {
                Name = httpContext.User.Identity.Name,
                Claims = GetCurrentUserClaims(httpContextAccessor, modules)
            });
        }

        public static async Task<IResult> GetCurrentUserNav(HttpContext httpContext, INavigationMenuService navigationMenuService)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Results.BadRequest("Unable to determine current user");
            }

            return Results.Ok(new UserNavViewModel
            {
                NavItems = await navigationMenuService.GetUserNavItemsAsync(httpContext)
            });
        }

        private static List<string> GetCurrentUserClaims(IHttpContextAccessor httpContextAccessor, IEnumerable<IModule> modules)
        {
            var claims = new List<string>();

            foreach (var module in modules)
            {
                module.AddClaims(httpContextAccessor, claims);
            }

            return claims.OrderBy(x => x).ToList();
        }
    }
}
