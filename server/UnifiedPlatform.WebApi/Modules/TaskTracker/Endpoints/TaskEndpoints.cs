using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class TaskEndpoints
    {
        public static void AddTaskEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath).WithTags("Tasks");

            group.MapGet("/tasks", async (ITaskService taskService) =>
            {
                return Results.Ok(await taskService.GetMyTasksAsync());
            }).WithName("GetMyTasks");

            group.MapGet("/tasks/{id:int}", async (int id, ITaskService taskService) =>
            {
                var task = await taskService.GetTaskByIdAsync(id);
                return task != null ? Results.Ok(task) : Results.NotFound();
            }).WithName("GetTaskById");

            group.MapPost("/tasks", async (TaskViewModel task, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await taskService.CreateTaskAsync(task);
                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyTaskCreatedAsync(result.ProjectId, result, username);

                return Results.Created($"{module.RootPath}/tasks/{result.Id}", result);
            }).WithName("CreateTask");

            group.MapPut("/tasks/{id:int}", async (int id, TaskViewModel task, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var result = await taskService.UpdateTaskAsync(id, task);
                    if (result == null) return Results.NotFound();
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyTaskUpdatedAsync(result.ProjectId, result, username);

                    return Results.Ok(result);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("UpdateTask");

            group.MapDelete("/tasks/{id:int}", async (int id, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var task = await taskService.GetTaskByIdAsync(id);
                var result = await taskService.DeleteTaskAsync(id);
                if (!result) return Results.NotFound();
                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyTaskDeletedAsync(task?.ProjectId, id, username);

                return Results.NoContent();
            }).WithName("DeleteTask");

            group.MapPost("/tasks/{id:int}/complete", async (int id, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await taskService.CompleteTaskAsync(id);
                if (result == null) return Results.NotFound();
                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyTaskUpdatedAsync(result.ProjectId, result, username);

                return Results.Ok(result);
            }).WithName("CompleteTask");

            group.MapPost("/tasks/{id:int}/uncomplete", async (int id, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                var result = await taskService.UncompleteTaskAsync(id);
                if (result == null) return Results.NotFound();
                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyTaskUpdatedAsync(result.ProjectId, result, username);

                return Results.Ok(result);
            }).WithName("UncompleteTask");

            group.MapPost("/tasks/{id:int}/assignees", async (int id, [FromBody] List<TaskAssigneeViewModel> assignees, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                await taskService.AddAssigneesAsync(id, assignees);

                var updatedTask = await taskService.GetTaskByIdAsync(id);
                if (updatedTask != null)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyTaskUpdatedAsync(updatedTask.ProjectId, updatedTask, username);
                }

                return Results.NoContent();
            }).WithName("AddTaskAssignees");

            group.MapDelete("/tasks/{id:int}/assignees/{email}", async (int id, string email, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                await taskService.RemoveAssigneeAsync(id, email);

                var updatedTask = await taskService.GetTaskByIdAsync(id);
                if (updatedTask != null)
                {
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyTaskUpdatedAsync(updatedTask.ProjectId, updatedTask, username);
                }

                return Results.NoContent();
            }).WithName("RemoveTaskAssignee");

            group.MapGet("/tasks/{id:int}/history", async (int id, ITaskService taskService) =>
            {
                return Results.Ok(await taskService.GetTaskHistoryAsync(id));
            }).WithName("GetTaskHistory");
        }
    }
}
