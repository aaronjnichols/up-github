namespace UnifiedPlatform.Common.Configuration
{
    public record EntraUserConfig
    {
        public string PhotoContainerName { get; init; } = "entra-user-photos";
        public long StalenessThresholdMs { get; init; } = 24 * 60 * 60 * 1000; // 24 hours
    }
}
