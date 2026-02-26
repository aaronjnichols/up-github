using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class UserSettingsEndpoints
    {
        public static void AddUserSettingsEndpoints(WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath).WithTags("Task Tracker User Settings");

            group.MapGet("/settings", async (IUserSettingsService userSettingsService) =>
            {
                return Results.Ok(await userSettingsService.GetSettingsAsync());
            })
            .WithName("GetTaskTrackerUserSettings");

            group.MapPut("/settings", async (UserSettingsViewModel model, IUserSettingsService userSettingsService) =>
            {
                return Results.Ok(await userSettingsService.UpdateSettingsAsync(model));
            })
            .WithName("UpdateTaskTrackerUserSettings");
        }
    }
}
