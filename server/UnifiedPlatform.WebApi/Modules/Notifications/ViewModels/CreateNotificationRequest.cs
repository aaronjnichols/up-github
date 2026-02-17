using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.Notifications.ViewModels
{
    public class CreateNotificationRequest
    {
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public string Recipient { get; set; } = string.Empty;
        public string Channel { get; set; } = "InApp";
        public InAppNotificationType Type { get; set; } = InAppNotificationType.Info;
        public NotificationPriority Priority { get; set; } = NotificationPriority.Normal;
        public bool IsHtml { get; set; }
        public long? ScheduledTimeUtc { get; set; }
    }
}
