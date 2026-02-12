using Microsoft.AspNetCore.Mvc;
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

            group.MapPost("/tasks", async (TaskViewModel task, ITaskService taskService) =>
            {
                var result = await taskService.CreateTaskAsync(task);
                return Results.Created($"{module.RootPath}/tasks/{result.Id}", result);
            }).WithName("CreateTask");

            group.MapPut("/tasks/{id:int}", async (int id, TaskViewModel task, ITaskService taskService) =>
            {
                try
                {
                    var result = await taskService.UpdateTaskAsync(id, task);
                    return result != null ? Results.Ok(result) : Results.NotFound();
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("UpdateTask");

            group.MapDelete("/tasks/{id:int}", async (int id, ITaskService taskService) =>
            {
                var result = await taskService.DeleteTaskAsync(id);
                return result ? Results.NoContent() : Results.NotFound();
            }).WithName("DeleteTask");

            group.MapPost("/tasks/{id:int}/complete", async (int id, ITaskService taskService) =>
            {
                var result = await taskService.CompleteTaskAsync(id);
                return result != null ? Results.Ok(result) : Results.NotFound();
            }).WithName("CompleteTask");

            group.MapPost("/tasks/{id:int}/uncomplete", async (int id, ITaskService taskService) =>
            {
                var result = await taskService.UncompleteTaskAsync(id);
                return result != null ? Results.Ok(result) : Results.NotFound();
            }).WithName("UncompleteTask");

            group.MapPost("/tasks/{id:int}/assignees", async (int id, [FromBody] List<TaskAssigneeViewModel> assignees, ITaskService taskService) =>
            {
                await taskService.AddAssigneesAsync(id, assignees);
                return Results.NoContent();
            }).WithName("AddTaskAssignees");

            group.MapDelete("/tasks/{id:int}/assignees/{email}", async (int id, string email, ITaskService taskService) =>
            {
                await taskService.RemoveAssigneeAsync(id, email);
                return Results.NoContent();
            }).WithName("RemoveTaskAssignee");

            group.MapGet("/tasks/{id:int}/history", async (int id, ITaskService taskService) =>
            {
                return Results.Ok(await taskService.GetTaskHistoryAsync(id));
            }).WithName("GetTaskHistory");
        }
    }
}
