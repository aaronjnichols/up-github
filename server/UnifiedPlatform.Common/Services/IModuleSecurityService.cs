using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services
{
    /// <summary>
    /// Service for managing module-specific security groups and roles.
    /// </summary>
    public interface IModuleSecurityService
    {
        /// <summary>
        /// Retrieves the security groups associated with a specific module and role type.
        /// </summary>
        /// <param name="moduleCode">The code representing the module.</param>
        /// <param name="roleType">The type of role (e.g., Admin, User).</param>
        /// <returns>A <see cref="Result{T}"/> containing a list of security group strings.</returns>
        Task<Result<IEnumerable<string>>> GetSecurityGroupsAsync(string moduleCode, string roleType);

        /// <summary>
        /// Invalidates the security group cache.
        /// </summary>
        void InvalidateCache();

        /// <summary>
        /// Retrieves all security groups defined across all modules.
        /// </summary>
        /// <returns>A <see cref="Result{T}"/> containing a list of module security group DTOs.</returns>
        Task<Result<List<ModuleSecurityGroupDto>>> GetAllSecurityGroupsAsync();

        /// <summary>
        /// Retrieves a specific security group by its identifier.
        /// </summary>
        /// <param name="id">The security group identifier.</param>
        /// <returns>A <see cref="Result{T}"/> containing the module security group DTO if found.</returns>
        Task<Result<ModuleSecurityGroupDto>> GetSecurityGroupByIdAsync(int id);

        /// <summary>
        /// Creates a new module security group entry.
        /// </summary>
        /// <param name="submission">The security group submission data.</param>
        /// <param name="user">The user creating the entry.</param>
        /// <returns>A <see cref="Result{T}"/> containing the created module security group DTO.</returns>
        Task<Result<ModuleSecurityGroupDto>> CreateSecurityGroupAsync(ModuleSecurityGroupSubmission submission, string user);

        /// <summary>
        /// Updates an existing module security group entry.
        /// </summary>
        /// <param name="id">The identifier of the security group to update.</param>
        /// <param name="submission">The updated security group data.</param>
        /// <param name="user">The user performing the update.</param>
        /// <returns>A <see cref="Result"/> indicating success or failure.</returns>
        Task<Result> UpdateSecurityGroupAsync(int id, ModuleSecurityGroupSubmission submission, string user);

        /// <summary>
        /// Deletes (soft-delete) a module security group entry.
        /// </summary>
        /// <param name="id">The identifier of the security group to delete.</param>
        /// <param name="user">The user performing the deletion.</param>
        /// <returns>A <see cref="Result"/> indicating success or failure.</returns>
        Task<Result> DeleteSecurityGroupAsync(int id, string user);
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
