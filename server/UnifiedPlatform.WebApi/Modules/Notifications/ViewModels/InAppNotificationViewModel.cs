namespace UnifiedPlatform.WebApi.Modules.Notifications.ViewModels
{
    public class InAppNotificationViewModel
    {
        public int Id { get; set; }
        public required string Title { get; set; }
        public required string Body { get; set; }
        public required string ToastType { get; set; }
        public long CreatedUtc { get; set; }
    }
}
