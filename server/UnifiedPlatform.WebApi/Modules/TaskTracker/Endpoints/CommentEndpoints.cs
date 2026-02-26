using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;

public static class CommentEndpoints
{
    public static void AddCommentEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(module.RootPath).WithTags("Comments");

        group.MapGet("/tasks/{taskId:int}/comments", async (int taskId, ICommentService commentService) =>
        {
            return Results.Ok(await commentService.GetCommentsAsync(taskId));
        }).WithName("GetTaskComments");

        group.MapPost("/tasks/{taskId:int}/comments", async (int taskId, CreateCommentRequest request, ICommentService commentService, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
        {
            var comment = await commentService.CreateCommentAsync(taskId, request);
            var task = await taskService.GetTaskByIdAsync(taskId);
            var username = currentUserService.GetCurrentUser();

            await notificationService.NotifyCommentCreatedAsync(task?.ProjectId, taskId, comment, username);

            return Results.Created($"{module.RootPath}/tasks/{taskId}/comments/{comment.Id}", comment);
        }).WithName("CreateTaskComment");

        group.MapPut("/tasks/{taskId:int}/comments/{commentId:int}", async (int taskId, int commentId, UpdateCommentRequest request, ICommentService commentService, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
        {
            var comment = await commentService.UpdateCommentAsync(commentId, request);
            if (comment == null) return Results.Forbid();

            var task = await taskService.GetTaskByIdAsync(taskId);
            var username = currentUserService.GetCurrentUser();

            await notificationService.NotifyCommentUpdatedAsync(task?.ProjectId, taskId, comment, username);

            return Results.Ok(comment);
        }).WithName("UpdateTaskComment");

        group.MapDelete("/tasks/{taskId:int}/comments/{commentId:int}", async (int taskId, int commentId, ICommentService commentService, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
        {
            var comment = await commentService.DeleteCommentAsync(commentId);
            if (comment == null) return Results.Forbid();

            var task = await taskService.GetTaskByIdAsync(taskId);
            var username = currentUserService.GetCurrentUser();

            await notificationService.NotifyCommentDeletedAsync(task?.ProjectId, taskId, comment, username);

            return Results.Ok(comment);
        }).WithName("DeleteTaskComment");
    }
}
