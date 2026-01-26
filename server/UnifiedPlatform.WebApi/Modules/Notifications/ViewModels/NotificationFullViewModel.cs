namespace UnifiedPlatform.WebApi.Modules.Notifications.ViewModels
{
    public class NotificationFullViewModel : NotificationViewModel
    {
        public string SenderIdentifier { get; set; } = string.Empty;
        public string Recipient { get; set; } = string.Empty;
        public int RetryCount { get; set; }
        public long? NextRetryTimeUtc { get; set; }
        public long? LockedUntilUtc { get; set; }
        public string? LockedBy { get; set; }
        public string? ErrorMessage { get; set; }
        public long ModifiedUtc { get; set; }
        public string ModifiedBy { get; set; } = string.Empty;
    }
}
