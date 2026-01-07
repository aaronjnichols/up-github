namespace UnifiedPlatform.Common.Configuration
{
    public class PDQConnectConfig
    {
        public required string ApiUrl { get; init; }
        public required string ApiKey { get; init; }
        public int RequestTimeoutSeconds { get; init; }
    }
}
