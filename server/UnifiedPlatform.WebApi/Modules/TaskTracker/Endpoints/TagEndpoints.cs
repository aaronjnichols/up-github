using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class TagEndpoints
    {
        public static void AddTagEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath).WithTags("Tags");

            group.MapGet("/tags/my", async (ITagService tagService) =>
            {
                return Results.Ok(await tagService.GetMyTagsAsync());
            }).WithName("GetMyTags");

            group.MapGet("/tags/project/{projectId:int}", async (int projectId, ITagService tagService) =>
            {
                try
                {
                    return Results.Ok(await tagService.GetProjectTagsAsync(projectId));
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("GetProjectTags");

            group.MapPost("/tags", async (TagViewModel tag, ITagService tagService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var result = await tagService.CreateTagAsync(tag);

                    if (result.ProjectId.HasValue)
                    {
                        var username = currentUserService.GetCurrentUser();
                        await notificationService.NotifyTagCreatedAsync(result.ProjectId.Value, result, username);
                    }

                    return Results.Created($"{module.RootPath}/tags/{result.Id}", result);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("CreateTag");

            group.MapPut("/tags/{id:int}", async (int id, TagViewModel tag, ITagService tagService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var result = await tagService.UpdateTagAsync(id, tag);
                    if (result == null) return Results.NotFound();

                    if (result.ProjectId.HasValue)
                    {
                        var username = currentUserService.GetCurrentUser();
                        await notificationService.NotifyTagUpdatedAsync(result.ProjectId.Value, result, username);
                    }

                    return Results.Ok(result);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("UpdateTag");

            group.MapDelete("/tags/{id:int}", async (int id, ITagService tagService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService, UnifiedPlatformDataContext dbContext) =>
            {
                try
                {
                    var tag = await dbContext.TaskTrackerTags
                        .Where(t => t.Id == id && !t.IsDeleted)
                        .Select(t => new { t.ProjectId })
                        .FirstOrDefaultAsync();

                    var result = await tagService.DeleteTagAsync(id);
                    if (!result) return Results.NotFound();

                    if (tag?.ProjectId.HasValue == true)
                    {
                        var username = currentUserService.GetCurrentUser();
                        await notificationService.NotifyTagDeletedAsync(tag.ProjectId.Value, id, username);
                    }

                    return Results.NoContent();
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("DeleteTag");
        }
    }
}
