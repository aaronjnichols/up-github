namespace UnifiedPlatform.Common.Configuration
{
    public record EntraUserConfig
    {
        public string PhotoContainerName { get; init; } = "entra-user-photos";
        public int SyncIntervalHours { get; init; } = 4;
        public int StartupDelaySeconds { get; init; } = 10;
        public int MaxBackoffDelayHours { get; init; } = 1;
        public int BatchSize { get; init; } = 50;
    }
}
