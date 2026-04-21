namespace UnifiedPlatform.Common.Configuration
{
    public record TaskTrackerRealtimeConfig
    {
        public required string ApiKey { get; init; } = string.Empty;
        public required string WebApiBaseUrl { get; init; } = string.Empty;
        public required int RequestTimeoutSeconds { get; init; } = 30;
    }
}
