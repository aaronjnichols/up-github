namespace UnifiedPlatform.Common.Services
{
    public interface INotificationQueueService
    {
        Task<int> QueueEmailAsync(
            string sender,
            string subject,
            string body,
            List<string> recipients,
            bool isHtml = false,
            long? scheduledTimeUtc = null,
            NotificationPriority priority = NotificationPriority.Normal,
            List<int>? fileAttachmentIds = null,
            string? metadata = null);

        Task<int> QueueSmsAsync(
            string senderPhone,
            string body,
            List<string> recipientPhones,
            long? scheduledTimeUtc = null,
            NotificationPriority priority = NotificationPriority.Normal);

        Task<int> QueueInAppAsync(
            string title,
            string body,
            string recipientUsername,
            InAppNotificationType notificationType = InAppNotificationType.Info,
            long? scheduledTimeUtc = null,
            NotificationPriority priority = NotificationPriority.Normal);
    }

    public enum NotificationPriority { Normal = 0, High = 1, Critical = 2 }

    public enum InAppNotificationType { Info = 0, Success = 1, Warning = 2, Error = 3 }

    public static class NotificationType
    {
        public const string Email = "Email";
        public const string Sms = "SMS";
        public const string Push = "Push";
        public const string InApp = "InApp";
    }
}
