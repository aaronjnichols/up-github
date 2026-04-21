namespace UnifiedPlatform.Service.Services;

public interface ITaskTrackerRealtimeNotifier
{
    Task NotifyTaskCreatedAsync(int projectId, int taskId, string triggeredBy, CancellationToken cancellationToken);
    Task NotifyCommentCreatedAsync(int projectId, int taskId, int commentId, string triggeredBy, CancellationToken cancellationToken);
}
