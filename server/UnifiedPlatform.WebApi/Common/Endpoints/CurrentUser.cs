using UnifiedPlatform.WebApi.Common.ViewModels;

namespace UnifiedPlatform.WebApi.Common.Endpoints
{
    public static class CurrentUserEndpoints
    {
        public static void AddCurrentUserEndpoints(this WebApplication app)
        {
            app.MapGet("/user", GetCurrentUser)
                .WithName("GetCurrentUser")
                .Produces<UserViewModel>(StatusCodes.Status200OK)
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
    }
}
