using UnifiedPlatform.WebApi.CurrentUser.Services;
using UnifiedPlatform.WebApi.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.CurrentUser.Endpoints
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

        public static IResult GetCurrentUser(HttpContext httpContext)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Results.BadRequest("Unable to determine current user");
            }

            return Results.Ok(new UserViewModel
            {
                Name = httpContext.User.Identity.Name
            });
        }

        public static IResult GetCurrentUserNav(HttpContext httpContext, INavigationMenuService navigationMenuService)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Results.BadRequest("Unable to determine current user");
            }

            return Results.Ok(new UserNavViewModel
            {
                NavItems = navigationMenuService.GetUserNavItems(httpContext)
            });
        }
    }
}
