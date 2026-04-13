using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class ProjectNotificationSettingsEndpoints
    {
        public static void AddProjectNotificationSettingsEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath).WithTags("Task Tracker Project Notification Settings");

            group.MapGet("/projects/{projectId:int}/notification-settings", async (int projectId, IProjectNotificationSettingsService service) =>
            {
                try
                {
                    return Results.Ok(await service.GetSettingsAsync(projectId));
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("GetTaskTrackerProjectNotificationSettings");

            group.MapPut("/projects/{projectId:int}/notification-settings", async (int projectId, ProjectNotificationSettingsViewModel model, IProjectNotificationSettingsService service) =>
            {
                try
                {
                    return Results.Ok(await service.UpdateSettingsAsync(projectId, model));
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("UpdateTaskTrackerProjectNotificationSettings");
        }
    }
}
