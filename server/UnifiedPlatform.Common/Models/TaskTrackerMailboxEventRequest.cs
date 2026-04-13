namespace UnifiedPlatform.Common.Models
{
    public class TaskTrackerMailboxEventRequest
    {
        public string EventType { get; set; } = string.Empty;
        public int ProjectId { get; set; }
        public int TaskId { get; set; }
        public int? CommentId { get; set; }
        public string TriggeredBy { get; set; } = string.Empty;
    }

    public static class TaskTrackerMailboxEventTypes
    {
        public const string TaskCreated = "TaskCreated";
        public const string CommentCreated = "CommentCreated";
    }
}
