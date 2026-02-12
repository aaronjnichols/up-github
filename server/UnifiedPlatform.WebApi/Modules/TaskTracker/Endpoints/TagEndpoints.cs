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
                return Results.Ok(await tagService.GetProjectTagsAsync(projectId));
            }).WithName("GetProjectTags");

            group.MapPost("/tags", async (TagViewModel tag, ITagService tagService) =>
            {
                var result = await tagService.CreateTagAsync(tag);
                return Results.Created($"{module.RootPath}/tags/{result.Id}", result);
            }).WithName("CreateTag");

            group.MapPut("/tags/{id:int}", async (int id, TagViewModel tag, ITagService tagService) =>
            {
                var result = await tagService.UpdateTagAsync(id, tag);
                return result != null ? Results.Ok(result) : Results.NotFound();
            }).WithName("UpdateTag");

            group.MapDelete("/tags/{id:int}", async (int id, ITagService tagService) =>
            {
                var result = await tagService.DeleteTagAsync(id);
                return result ? Results.NoContent() : Results.NotFound();
            }).WithName("DeleteTag");
        }
    }
}
