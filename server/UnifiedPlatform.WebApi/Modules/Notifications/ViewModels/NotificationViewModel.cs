namespace UnifiedPlatform.WebApi.Modules.Notifications.ViewModels
{
    public class NotificationViewModel
    {
        public int Id { get; set; }
        public required string Type { get; set; }
        public string? Subject { get; set; }
        public string Body { get; set; } = string.Empty;
        public bool IsHtml { get; set; }
        public string? Metadata { get; set; }
        public int Priority { get; set; }
        public long ScheduledSendTimeUtc { get; set; }
        public long CreatedUtc { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public long? SentTimeUtc { get; set; }
        public long? ReadTimeUtc { get; set; }
        public string Status { get; set; } = string.Empty;
    }
}
