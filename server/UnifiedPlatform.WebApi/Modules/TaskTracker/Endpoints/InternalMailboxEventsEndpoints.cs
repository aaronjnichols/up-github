using UnifiedPlatform.Common.Models;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Security;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;

public static class InternalMailboxEventsEndpoints
{
    public static void AddInternalMailboxEventsEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(module.RootPath).WithTags("Task Tracker Internal");

        group.MapPost("/internal/mailbox-events", HandleMailboxEventAsync)
            .RequireAuthorization(TaskTrackerAuthorizationPolicies.TaskTrackerInternalApiKeyVerification)
            .WithName("HandleTaskTrackerMailboxEvent");
    }

    private static async Task<IResult> HandleMailboxEventAsync(
        TaskTrackerMailboxEventRequest request,
        ITaskService taskService,
        ICommentService commentService,
        ITaskTrackerNotificationService notificationService)
    {
        if (string.IsNullOrWhiteSpace(request.EventType) || string.IsNullOrWhiteSpace(request.TriggeredBy))
        {
            return Results.BadRequest(new { error = "EventType and TriggeredBy are required." });
        }

        if (request.ProjectId <= 0 || request.TaskId <= 0)
        {
            return Results.BadRequest(new { error = "ProjectId and TaskId must be greater than zero." });
        }

        if (request.EventType == TaskTrackerMailboxEventTypes.TaskCreated)
        {
            var task = await taskService.GetTaskByIdAsync(request.TaskId);
            if (task == null)
            {
                return Results.NotFound();
            }

            await notificationService.NotifyTaskCreatedAsync(request.ProjectId, task, request.TriggeredBy);
            return TypedResults.NoContent();
        }

        if (request.EventType == TaskTrackerMailboxEventTypes.CommentCreated)
        {
            if (request.CommentId is null or <= 0)
            {
                return Results.BadRequest(new { error = "CommentId is required for comment events." });
            }

            var comment = await commentService.GetCommentByIdAsync(request.CommentId.Value);
            if (comment == null)
            {
                return Results.NotFound();
            }

            await notificationService.NotifyCommentCreatedAsync(request.ProjectId, request.TaskId, comment, request.TriggeredBy);
            return TypedResults.NoContent();
        }

        return Results.BadRequest(new { error = $"Unsupported event type '{request.EventType}'." });
    }
}
