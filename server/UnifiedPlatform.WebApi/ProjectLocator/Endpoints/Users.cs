
namespace UnifiedPlatform.WebApi.ProjectLocator.Endpoints
{
    public static class UserEndpoints
    {
        public static void AddUserEndpoints(this WebApplication app, string adminGroup)
        {
            app.MapGet("/projectlocator/users/current/is-admin", (HttpContext httpContext) => GetCurrentUser(httpContext, adminGroup)).RequireAuthorization();
        }

        public static IResult GetCurrentUser(HttpContext httpContext, string adminGroup)
        {
            try
            {
                return Results.Ok(httpContext.User.IsInRole(adminGroup));
            }
            catch
            {
                return Results.InternalServerError("An error occurred while checking user role.");
            }
        }
    }
}
