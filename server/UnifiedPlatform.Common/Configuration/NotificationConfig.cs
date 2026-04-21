namespace UnifiedPlatform.Common.Configuration
{
    public class NotificationConfig
    {
        public required string SystemSenderEmail { get; set; }
        public required string InAppSenderIdentifier { get; set; }
        public required string ClientAppUrl { get; set; }
    }
}
