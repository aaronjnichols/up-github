namespace UnifiedPlatform.Common.Configuration
{
    public record NavigationRouteConfig
    {
        public required string UserGroup { get; init; }
        public required string AdminGroup { get; init; }
    }
}
