using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class UserSearchEndpoints
    {
        public static void AddUserSearchEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath).WithTags("UserSearch");

            group.MapGet("/users/search", async (string query, IUserSearchService userSearchService) =>
            {
                if (string.IsNullOrWhiteSpace(query)) return Results.BadRequest("Query is required.");
                var results = await userSearchService.SearchUsersAsync(query);
                return Results.Ok(results);
            }).WithName("SearchTaskTrackerUsers");
        }
    }
}
