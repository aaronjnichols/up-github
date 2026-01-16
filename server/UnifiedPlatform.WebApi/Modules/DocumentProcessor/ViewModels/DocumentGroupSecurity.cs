namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels
{
    public record DocumentGroupSecurityGroupResponse
    {
        public int Id { get; init; }
        public int DocumentGroupId { get; init; }
        public required string SecurityGroup { get; init; }
        public string? Description { get; init; }
        public string GroupType { get; init; } = "AD";
        public Guid? EntraGroupId { get; init; }
        public bool IsEnabled { get; init; }
        public long CreatedUtc { get; init; }
        public required string CreatedBy { get; init; }
        public long ModifiedUtc { get; init; }
        public required string ModifiedBy { get; init; }
    }

    public record DocumentGroupSecurityGroupSubmission
    {
        public required string SecurityGroup { get; init; }
        public string? Description { get; init; }
        public string GroupType { get; init; } = "AD";
        public Guid? EntraGroupId { get; init; }
        public bool IsEnabled { get; init; } = true;
    }
}
