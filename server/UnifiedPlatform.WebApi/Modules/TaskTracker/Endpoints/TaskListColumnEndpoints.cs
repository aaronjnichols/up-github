using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;

public static class TaskListColumnEndpoints
{
    public static void AddTaskListColumnEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(module.RootPath).WithTags("TaskListColumns");

        group.MapGet("/projects/{projectId:int}/task-list-columns", async (int projectId, ITaskListColumnService service) =>
        {
            var columns = await service.GetColumnsAsync(projectId);
            return Results.Ok(new TaskListColumnsResponse { Columns = columns });
        });

        group.MapPut("/projects/{projectId:int}/task-list-columns", async (int projectId, [FromBody] SaveTaskListColumnsRequest request, ITaskListColumnService service, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
        {
            try
            {
                await EnsureProjectAdminAsync(projectId, service);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }

            var result = await service.SaveColumnsAsync(projectId, request.Columns);
            if (result.IsSuccess)
            {
                var username = currentUserService.GetCurrentUser();
                await notificationService.NotifyColumnsUpdatedAsync(projectId, result.Value!, username);
                return Results.Ok(new TaskListColumnsResponse { Columns = result.Value! });
            }

            return result.Error.ToProblemResult();
        });

        group.MapPost("/projects/{projectId:int}/task-list-columns/reset", async (int projectId, ITaskListColumnService service, ITaskTrackerNotificationService notificationService, ICurrentUserService currentUserService) =>
        {
            try
            {
                await EnsureProjectAdminAsync(projectId, service);
            }
            catch (UnauthorizedAccessException)
            {
                return Results.Forbid();
            }

            var columns = await service.ResetColumnsAsync(projectId);

            var username = currentUserService.GetCurrentUser();
            await notificationService.NotifyColumnsUpdatedAsync(projectId, columns, username);

            return Results.Ok(new TaskListColumnsResponse { Columns = columns });
        });

        group.MapGet("/personal/task-list-columns", async (ITaskListColumnService service) =>
        {
            var columns = await service.GetPersonalColumnsAsync();
            return Results.Ok(new TaskListColumnsResponse { Columns = columns });
        });

        group.MapPut("/personal/task-list-columns", async ([FromBody] SaveTaskListColumnsRequest request, ITaskListColumnService service) =>
        {
            var result = await service.SavePersonalColumnsAsync(request.Columns);
            if (result.IsSuccess)
            {
                return Results.Ok(new TaskListColumnsResponse { Columns = result.Value! });
            }

            return result.Error.ToProblemResult();
        });

        group.MapPost("/personal/task-list-columns/reset", async (ITaskListColumnService service) =>
        {
            var columns = await service.ResetPersonalColumnsAsync();
            return Results.Ok(new TaskListColumnsResponse { Columns = columns });
        });

        group.MapGet("/team/task-list-columns", async (ITaskListColumnService service) =>
        {
            var columns = await service.GetTeamColumnsAsync();
            return Results.Ok(new TaskListColumnsResponse { Columns = columns });
        });

        group.MapPut("/team/task-list-columns", async ([FromBody] SaveTaskListColumnsRequest request, ITaskListColumnService service) =>
        {
            var result = await service.SaveTeamColumnsAsync(request.Columns);
            if (result.IsSuccess)
            {
                return Results.Ok(new TaskListColumnsResponse { Columns = result.Value! });
            }

            return result.Error.ToProblemResult();
        });

        group.MapPost("/team/task-list-columns/reset", async (ITaskListColumnService service) =>
        {
            var columns = await service.ResetTeamColumnsAsync();
            return Results.Ok(new TaskListColumnsResponse { Columns = columns });
        });
    }

    private static async Task EnsureProjectAdminAsync(int projectId, ITaskListColumnService service)
    {
        if (service is not TaskListColumnService concreteService)
        {
            throw new InvalidOperationException("TaskListColumnService is required for project admin verification.");
        }

        await concreteService.EnsureProjectAdminAsync(projectId);
    }
}
