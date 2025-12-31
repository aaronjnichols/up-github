namespace UnifiedPlatform.Common.Services
{
    public interface IModuleSecurityService
    {
        Task<string> GetSecurityGroupAsync(string moduleCode, string roleType);
        Task<List<ModuleSecurityGroupDto>> GetSecurityGroupsForModuleRoleAsync(string moduleCode, string roleType);
        void InvalidateCache();
        Task<List<ModuleSecurityGroupDto>> GetAllSecurityGroupsAsync();
        Task<ModuleSecurityGroupDto?> GetSecurityGroupByIdAsync(int id);
        Task<ModuleSecurityGroupDto> CreateSecurityGroupAsync(ModuleSecurityGroupSubmission submission, string user);
        Task UpdateSecurityGroupAsync(int id, ModuleSecurityGroupSubmission submission, string user);
        Task DeleteSecurityGroupAsync(int id, string user);
    }

    public record ModuleSecurityGroupDto
    {
        public int Id { get; init; }
        public required string ModuleCode { get; init; }
        public required string RoleType { get; init; }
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

    public record ModuleSecurityGroupSubmission
    {
        public required string ModuleCode { get; init; }
        public required string RoleType { get; init; }
        public required string SecurityGroup { get; init; }
        public string? Description { get; init; }
        public string GroupType { get; init; } = "AD";
        public Guid? EntraGroupId { get; init; }
        public bool IsEnabled { get; init; }
    }
}
