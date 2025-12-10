namespace UnifiedPlatform.Common.Configuration
{
    public record ProjectFolderCreatorConfig
    {
        public required string UserGroup { get; init; }
        public required string AdminGroup { get; init; }
        public required string ContainerName { get; init; }
    }
}
