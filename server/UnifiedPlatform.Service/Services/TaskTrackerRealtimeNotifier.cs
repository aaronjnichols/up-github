using System.Net.Http.Json;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Service.Services;

public class TaskTrackerRealtimeNotifier(
    HttpClient httpClient,
    IConfigurationService configurationService) : ITaskTrackerRealtimeNotifier
{
    public Task NotifyTaskCreatedAsync(int projectId, int taskId, string triggeredBy, CancellationToken cancellationToken)
    {
        return SendAsync(new TaskTrackerMailboxEventRequest
        {
            EventType = TaskTrackerMailboxEventTypes.TaskCreated,
            ProjectId = projectId,
            TaskId = taskId,
            TriggeredBy = triggeredBy
        }, cancellationToken);
    }

    public Task NotifyCommentCreatedAsync(int projectId, int taskId, int commentId, string triggeredBy, CancellationToken cancellationToken)
    {
        return SendAsync(new TaskTrackerMailboxEventRequest
        {
            EventType = TaskTrackerMailboxEventTypes.CommentCreated,
            ProjectId = projectId,
            TaskId = taskId,
            CommentId = commentId,
            TriggeredBy = triggeredBy
        }, cancellationToken);
    }

    private async Task SendAsync(TaskTrackerMailboxEventRequest request, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "task-tracker/internal/mailbox-events")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("X-Api-Key", configurationService.TaskTrackerRealtimeConfig.ApiKey);

        using var response = await httpClient.SendAsync(message, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
