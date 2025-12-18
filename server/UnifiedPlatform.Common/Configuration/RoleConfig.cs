namespace UnifiedPlatform.Common.Configuration
{
    public record RoleConfig
    {
        public required string UserGroup { get; init; }
        public required string AdminGroup { get; init; }
    }
}
