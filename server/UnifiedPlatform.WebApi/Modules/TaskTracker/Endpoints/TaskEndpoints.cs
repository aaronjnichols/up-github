using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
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

            group.MapGet("/tasks/team", async (ITaskService taskService) =>
            {
                try
                {
                    return Results.Ok(await taskService.GetMyTeamTasksAsync());
                }
                catch (InvalidOperationException ex)
                {
                    return Error.Validation(ex.Message).ToProblemResult();
                }
            }).WithName("GetMyTeamTasks");

            group.MapGet("/tasks/{id:int}", async (int id, ITaskService taskService) =>
            {
                var task = await taskService.GetTaskByIdAsync(id);
                return task != null ? Results.Ok(task) : Results.NotFound();
            }).WithName("GetTaskById");

            group.MapGet("/tasks/{id:int}/attachments", GetTaskAttachmentsAsync)
                .WithName("GetTaskAttachments");

            group.MapPost("/tasks/{id:int}/attachments", UploadTaskAttachmentAsync)
                .WithName("UploadTaskAttachment");

            group.MapDelete("/tasks/{id:int}/attachments/{attachmentId:int}", DeleteTaskAttachmentAsync)
                .WithName("DeleteTaskAttachment");

            group.MapPost("/tasks", async (TaskViewModel task, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var result = await taskService.CreateTaskAsync(task);
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyTaskCreatedAsync(result.ProjectId, result, username);

                    return Results.Created($"{module.RootPath}/tasks/{result.Id}", result);
                }
                catch (ArgumentException ex)
                {
                    return Error.Validation(ex.Message).ToProblemResult();
                }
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
                catch (ArgumentException ex)
                {
                    return Error.Validation(ex.Message).ToProblemResult();
                }
            }).WithName("UpdateTask");

            group.MapDelete("/tasks/{id:int}", async (int id, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var task = await taskService.GetTaskByIdAsync(id);
                    var result = await taskService.DeleteTaskAsync(id);
                    if (!result) return Results.NotFound();
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyTaskDeletedAsync(task?.ProjectId, id, username);

                    return Results.NoContent();
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("DeleteTask");

            group.MapPost("/tasks/{id:int}/complete", async (int id, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var result = await taskService.CompleteTaskAsync(id);
                    if (result == null) return Results.NotFound();
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyTaskUpdatedAsync(result.ProjectId, result, username);

                    return Results.Ok(result);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
                catch (ArgumentException ex)
                {
                    return Error.Validation(ex.Message).ToProblemResult();
                }
            }).WithName("CompleteTask");

            group.MapPost("/tasks/{id:int}/uncomplete", async (int id, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var result = await taskService.UncompleteTaskAsync(id);
                    if (result == null) return Results.NotFound();
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyTaskUpdatedAsync(result.ProjectId, result, username);

                    return Results.Ok(result);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("UncompleteTask");

            group.MapPost("/tasks/{id:int}/assignees", async (int id, [FromBody] List<TaskAssigneeViewModel> assignees, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    await taskService.AddAssigneesAsync(id, assignees);

                    var updatedTask = await taskService.GetTaskByIdAsync(id);
                    if (updatedTask != null)
                    {
                        var username = currentUserService.GetCurrentUser();
                        await notificationService.NotifyTaskUpdatedAsync(updatedTask.ProjectId, updatedTask, username);
                    }

                    return Results.NoContent();
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("AddTaskAssignees");

            group.MapDelete("/tasks/{id:int}/assignees/{email}", async (int id, string email, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    await taskService.RemoveAssigneeAsync(id, email);

                    var updatedTask = await taskService.GetTaskByIdAsync(id);
                    if (updatedTask != null)
                    {
                        var username = currentUserService.GetCurrentUser();
                        await notificationService.NotifyTaskUpdatedAsync(updatedTask.ProjectId, updatedTask, username);
                    }

                    return Results.NoContent();
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("RemoveTaskAssignee");

            group.MapGet("/tasks/{id:int}/history", async (int id, ITaskService taskService) =>
            {
                return Results.Ok(await taskService.GetTaskHistoryAsync(id));
            }).WithName("GetTaskHistory");

            group.MapPut("/tasks/{id:int}/reorder", async (int id, [FromBody] ReorderTaskRequest request, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var result = await taskService.ReorderTaskAsync(id, request.OrderIndex);
                    if (result == null) return Results.NotFound();
                    var username = currentUserService.GetCurrentUser();
                    await notificationService.NotifyTaskUpdatedAsync(result.ProjectId, result, username);
                    return Results.Ok(result);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("ReorderTask");

            group.MapPut("/tasks/reorder", async ([FromBody] ReorderTasksRequest request, ITaskService taskService, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
            {
                try
                {
                    var results = await taskService.ReorderTasksAsync(request.TaskOrders, request.MovedTaskId);
                    var username = currentUserService.GetCurrentUser();
                    foreach (var task in results)
                    {
                        await notificationService.NotifyTaskUpdatedAsync(task.ProjectId, task, username);
                    }
                    return Results.Ok(results);
                }
                catch (UnauthorizedAccessException)
                {
                    return Results.Forbid();
                }
            }).WithName("ReorderTasks");
        }

        private static async Task<IResult> GetTaskAttachmentsAsync(int id, ITaskService taskService)
        {
            try
            {
                return Results.Ok(await taskService.GetTaskAttachmentsAsync(id));
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        }

        private static async Task<IResult> UploadTaskAttachmentAsync(int id, HttpRequest request, ITaskService taskService)
        {
            if (!request.HasFormContentType)
            {
                return Results.BadRequest(new { error = "Request must be a form-data request." });
            }

            var form = await request.ReadFormAsync();
            var file = form.Files.GetFile("file");
            if (file == null)
            {
                return Results.BadRequest(new { error = "No file was uploaded." });
            }

            using var ms = new MemoryStream();
            await file.CopyToAsync(ms);

            var fileContent = new FileContent
            {
                FileName = file.FileName,
                ContentType = file.ContentType,
                Bytes = ms.ToArray()
            };

            try
            {
                return Results.Ok(await taskService.AddTaskAttachmentAsync(id, fileContent));
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        }

        private static async Task<IResult> DeleteTaskAttachmentAsync(int id, int attachmentId, ITaskService taskService)
        {
            try
            {
                return Results.Ok(await taskService.RemoveTaskAttachmentAsync(id, attachmentId));
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }
        }
    }
}
