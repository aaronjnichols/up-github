namespace UnifiedPlatform.Common.Configuration
{
    public record ProjectLocatorConfig
    {
        public required string AdminGroup { get; init; } = string.Empty;
        public required string ApiKey { get; init; } = string.Empty;
    }
}
