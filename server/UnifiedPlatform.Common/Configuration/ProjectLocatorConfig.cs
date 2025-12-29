namespace UnifiedPlatform.Common.Configuration
{
    public record ProjectLocatorConfig
    {
        public required string ApiKey { get; init; } = string.Empty;
    }
}
