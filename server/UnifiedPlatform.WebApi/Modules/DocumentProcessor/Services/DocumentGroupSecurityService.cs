using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DocumentProcessingSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels;
using DocProcModule = UnifiedPlatform.WebApi.Modules.DocumentProcessor.Module;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services
{
    /// <summary>
    /// Service for managing document group security.
    /// </summary>
    public interface IDocumentGroupSecurityService
    {
        /// <summary>
        /// Gets the security groups for a specific document group.
        /// </summary>
        /// <param name="documentGroupId">The document group identifier.</param>
        /// <returns>A list of security group responses.</returns>
        Task<List<DocumentGroupSecurityGroupResponse>> GetSecurityGroupsForDocumentGroupAsync(int documentGroupId);

        /// <summary>
        /// Creates a new security group entry for a document group.
        /// </summary>
        /// <param name="documentGroupId">The document group identifier.</param>
        /// <param name="submission">The security group submission data.</param>
        /// <param name="user">The user who is creating the security group.</param>
        /// <returns>The created security group response.</returns>
        Task<DocumentGroupSecurityGroupResponse> CreateSecurityGroupAsync(int documentGroupId, DocumentGroupSecurityGroupSubmission submission, string user);

        /// <summary>
        /// Updates an existing security group entry.
        /// </summary>
        /// <param name="id">The identifier of the security group to update.</param>
        /// <param name="submission">The updated security group data.</param>
        /// <param name="user">The user who is updating the security group.</param>
        Task UpdateSecurityGroupAsync(int id, DocumentGroupSecurityGroupSubmission submission, string user);

        /// <summary>
        /// Deletes a security group entry.
        /// </summary>
        /// <param name="id">The identifier of the security group to delete.</param>
        /// <param name="user">The user who is deleting the security group.</param>
        Task DeleteSecurityGroupAsync(int id, string user);

        /// <summary>
        /// Checks if the current user has access to a specific document group.
        /// </summary>
        /// <param name="documentGroupId">The document group identifier.</param>
        /// <returns>True if the user has access; otherwise, false.</returns>
        Task<bool> UserHasAccessToDocumentGroupAsync(int documentGroupId);

        /// <summary>
        /// Retrieves the identifiers of all document groups that the current user has access to.
        /// </summary>
        /// <returns>A list of accessible document group identifiers.</returns>
        Task<List<int>> GetAccessibleDocumentGroupIdsAsync();

        /// <summary>
        /// Checks if a document group has security configured and enabled.
        /// </summary>
        /// <param name="documentGroupId">The document group identifier.</param>
        /// <returns>True if security is configured; otherwise, false.</returns>
        Task<bool> DocumentGroupHasSecurityConfiguredAsync(int documentGroupId);
    }

    public class DocumentGroupSecurityService : IDocumentGroupSecurityService
    {
        private readonly ICurrentUserService _currentUserService;
        private readonly UnifiedPlatformDataContext _context;
        private readonly IModuleSecurityService _moduleSecurityService;
        private readonly DocProcModule _module;

        public DocumentGroupSecurityService(
            ICurrentUserService currentUserService,
            UnifiedPlatformDataContext context,
            IModuleSecurityService moduleSecurityService,
            DocProcModule module
        )
        {
            _currentUserService = currentUserService;
            _context = context;
            _moduleSecurityService = moduleSecurityService;
            _module = module;
        }

        /// <inheritdoc />
        public async Task<List<DocumentGroupSecurityGroupResponse>> GetSecurityGroupsForDocumentGroupAsync(int documentGroupId)
        {
            return await _context.DocumentProcessingDocumentGroupSecurityGroups
                .AsNoTracking()
                .Where(x => x.DocumentGroupId == documentGroupId && !x.IsDeleted)
                .OrderBy(x => x.GroupType)
                .ThenBy(x => x.SecurityGroup)
                .Select(x => new DocumentGroupSecurityGroupResponse
                {
                    Id = x.Id,
                    DocumentGroupId = x.DocumentGroupId,
                    SecurityGroup = x.SecurityGroup,
                    Description = x.Description,
                    GroupType = x.GroupType,
                    EntraGroupId = x.EntraGroupId,
                    IsEnabled = x.IsEnabled,
                    CreatedUtc = x.CreatedUtc,
                    CreatedBy = x.CreatedBy,
                    ModifiedUtc = x.ModifiedUtc,
                    ModifiedBy = x.ModifiedBy
                })
                .ToListAsync();
        }

        /// <inheritdoc />
        public async Task<DocumentGroupSecurityGroupResponse> CreateSecurityGroupAsync(
            int documentGroupId,
            DocumentGroupSecurityGroupSubmission submission,
            string user)
        {
            var documentProcessingDocumentGroupSecurityGroup = new DocumentProcessingDocumentGroupSecurityGroup
            {
                DocumentGroupId = documentGroupId,
                SecurityGroup = submission.SecurityGroup,
                Description = submission.Description,
                GroupType = submission.GroupType,
                EntraGroupId = submission.EntraGroupId,
                IsEnabled = submission.IsEnabled,
            };

            _context.DocumentProcessingDocumentGroupSecurityGroups.Add(documentProcessingDocumentGroupSecurityGroup);

            await _context.SaveChangesAsync();

            return new DocumentGroupSecurityGroupResponse
            {
                Id = documentProcessingDocumentGroupSecurityGroup.Id,
                DocumentGroupId = documentGroupId,
                SecurityGroup = submission.SecurityGroup,
                Description = submission.Description,
                GroupType = submission.GroupType,
                EntraGroupId = submission.EntraGroupId,
                IsEnabled = submission.IsEnabled,
                CreatedUtc = documentProcessingDocumentGroupSecurityGroup.CreatedUtc,
                CreatedBy = documentProcessingDocumentGroupSecurityGroup.CreatedBy,
                ModifiedUtc = documentProcessingDocumentGroupSecurityGroup.ModifiedUtc,
                ModifiedBy = documentProcessingDocumentGroupSecurityGroup.ModifiedBy
            };
        }

        /// <inheritdoc />
        public async Task UpdateSecurityGroupAsync(int id, DocumentGroupSecurityGroupSubmission submission, string user)
        {
            var documentProcessingDocumentGroupSecurityGroup = await _context.DocumentProcessingDocumentGroupSecurityGroups
                .Where(x => x.Id == id && !x.IsDeleted)
                .FirstOrDefaultAsync();

            if (documentProcessingDocumentGroupSecurityGroup == null) return;

            documentProcessingDocumentGroupSecurityGroup.SecurityGroup = submission.SecurityGroup;
            documentProcessingDocumentGroupSecurityGroup.Description = submission.Description;
            documentProcessingDocumentGroupSecurityGroup.GroupType = submission.GroupType;
            documentProcessingDocumentGroupSecurityGroup.EntraGroupId = submission.EntraGroupId;
            documentProcessingDocumentGroupSecurityGroup.IsEnabled = submission.IsEnabled;

            await _context.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task DeleteSecurityGroupAsync(int id, string user)
        {
            var entity = await _context.DocumentProcessingDocumentGroupSecurityGroups
                .Where(x => x.Id == id && !x.IsDeleted)
                .FirstOrDefaultAsync();

            if (entity == null) return;

            entity.IsDeleted = true;

            await _context.SaveChangesAsync();
        }

        /// <inheritdoc />
        public async Task<bool> DocumentGroupHasSecurityConfiguredAsync(int documentGroupId)
        {
            return await _context.DocumentProcessingDocumentGroupSecurityGroups
                .AnyAsync(x => x.DocumentGroupId == documentGroupId && x.IsEnabled && !x.IsDeleted);
        }

        /// <inheritdoc />
        public async Task<bool> UserHasAccessToDocumentGroupAsync(
            int documentGroupId)
        {
            // Administrators have access to everything
            var adminGroup = await _moduleSecurityService.GetSecurityGroupAsync(_module.ModuleCode, ModuleRoleType.Admin.Name);

            if (await _currentUserService.IsInSecurityGroup(adminGroup))
                return true;

            var securityGroups = await _context.DocumentProcessingDocumentGroupSecurityGroups
                .AsNoTracking()
                .Where(x => x.DocumentGroupId == documentGroupId && x.IsEnabled && !x.IsDeleted)
                .ToListAsync();

            // If no security is configured, allow access (open by default)
            if (!securityGroups.Any())
                return true;

            // Check AD groups
            var adGroups = securityGroups.Where(g => g.GroupType == "AD").ToList();
            foreach (var group in adGroups)
            {
                var isMember = await _currentUserService.IsInSecurityGroup(group.SecurityGroup);

                if (isMember)
                    return true;
            }

            // Check Entra groups
            var entraGroups = securityGroups
                .Where(g => g.GroupType == "EntraDynamic" && g.EntraGroupId.HasValue)
                .ToList();

            foreach (var group in entraGroups)
            {
                var isMember = await _currentUserService.IsInSecurityGroup(group.EntraGroupId.ToString()!);

                if (isMember)
                    return true;
            }

            return false;
        }

        /// <inheritdoc />
        public async Task<List<int>> GetAccessibleDocumentGroupIdsAsync()
        {
            var allGroups = await _context.DocumentProcessingDocumentGroups
                .AsNoTracking()
                .Where(x => !x.IsDeleted && x.IsActive)
                .Select(x => new { x.Id })
                .ToListAsync();

            var accessibleIds = new List<int>();

            foreach (var group in allGroups)
            {
                if (await UserHasAccessToDocumentGroupAsync(group.Id))
                {
                    accessibleIds.Add(group.Id);
                }
            }

            return accessibleIds;
        }
    }
}
