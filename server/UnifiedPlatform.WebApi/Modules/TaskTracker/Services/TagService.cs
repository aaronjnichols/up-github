using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;

using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public class TagService(
        UnifiedPlatformDataContext context,
        ICurrentUserService currentUserService,
        IUserService userService,
        IEntraUserService entraUserService) : ITagService
    {
        public async Task<IEnumerable<TagViewModel>> GetMyTagsAsync()
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            var tags = await context.TaskTrackerTags
                .Include(t => t.OwnerEntraUser)
                .Where(t => !t.IsDeleted && t.OwnerEntraUserId == entraUserId)
                .OrderBy(t => t.Name)
                .Select(t => MapToViewModel(t))
                .ToListAsync();

            return tags;
        }

        public async Task<IEnumerable<TagViewModel>> GetProjectTagsAsync(int projectId)
        {
            var currentEntraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanAccessProjectAsync(projectId, currentEntraUserId);

            var tags = await context.TaskTrackerTags
                .Include(t => t.OwnerEntraUser)
                .Where(t => !t.IsDeleted && t.ProjectId == projectId)
                .OrderBy(t => t.Name)
                .Select(t => MapToViewModel(t))
                .ToListAsync();

            return tags;
        }

        public async Task<TagViewModel> CreateTagAsync(TagViewModel model)
        {
            var userEmail = currentUserService.GetCurrentUser();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentEntraUserId = await GetCurrentEntraUserIdAsync();

            int? ownerEntraUserId = null;

            if (model.ProjectId == null)
            {
                ownerEntraUserId = currentEntraUserId;
            }
            else
            {
                await EnsureCanAccessProjectAsync(model.ProjectId.Value, currentEntraUserId);
            }

            var tag = new TaskTrackerTag
            {
                Name = model.Name,
                Color = model.Color,
                ProjectId = model.ProjectId,
                OwnerEntraUserId = ownerEntraUserId,
                CreatedUtc = now,
                CreatedBy = userEmail,
                ModifiedUtc = now,
                ModifiedBy = userEmail,
                IsDeleted = false
            };

            context.TaskTrackerTags.Add(tag);
            await context.SaveChangesAsync();

            var createdTag = await context.TaskTrackerTags
                .Include(t => t.OwnerEntraUser)
                .FirstAsync(t => t.Id == tag.Id);

            return MapToViewModel(createdTag);
        }

        public async Task<TagViewModel?> UpdateTagAsync(int id, TagViewModel model)
        {
            var tag = await context.TaskTrackerTags
                .Include(t => t.OwnerEntraUser)
                .FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (tag == null) return null;
            var currentEntraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanMutateTagAsync(tag, currentEntraUserId);

            var userEmail = currentUserService.GetCurrentUser();
            tag.Name = model.Name;
            tag.Color = model.Color;
            tag.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            tag.ModifiedBy = userEmail;

            await context.SaveChangesAsync();
            return MapToViewModel(tag);
        }

        public async Task<bool> DeleteTagAsync(int id)
        {
            var tag = await context.TaskTrackerTags.FirstOrDefaultAsync(t => t.Id == id && !t.IsDeleted);
            if (tag == null) return false;
            var currentEntraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureCanMutateTagAsync(tag, currentEntraUserId);

            tag.IsDeleted = true;
            tag.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            tag.ModifiedBy = currentUserService.GetCurrentUser();

            await context.SaveChangesAsync();
            return true;
        }

        private static TagViewModel MapToViewModel(TaskTrackerTag tag)
        {
            return new TagViewModel
            {
                Id = tag.Id,
                Name = tag.Name,
                Color = tag.Color,
                Owner = tag.OwnerEntraUser != null ? new UserInfoViewModel
                {
                    Id = tag.OwnerEntraUser.Id.ToString(),
                    Email = tag.OwnerEntraUser.Email,
                    DisplayName = tag.OwnerEntraUser.DisplayName,
                    JobTitle = tag.OwnerEntraUser.JobTitle,
                    Department = tag.OwnerEntraUser.Department,
                    OfficeLocation = tag.OwnerEntraUser.OfficeLocation,
                    PhotoUrl = null
                } : null,
                ProjectId = tag.ProjectId,
                CreatedUtc = tag.CreatedUtc,
                CreatedBy = tag.CreatedBy
            };
        }

        private async Task<int> GetCurrentEntraUserIdAsync()
        {
            var userId = currentUserService.GetCurrentUserId();
            var username = currentUserService.GetCurrentUser();

            if (userId == username)
            {
                userId = await userService.GetUserIdAsync(username) ?? userId;
            }

            var userDetails = await userService.GetUserDetailsAsync(username);
            var userEmail = userDetails?.Email ?? username;
            var displayName = userDetails?.DisplayName ?? username;

            var entraUser = await entraUserService.GetOrCreateUserAsync(userId, userEmail, displayName);
            return entraUser.Id;
        }

        private async Task EnsureCanAccessProjectAsync(int projectId, int entraUserId)
        {
            var isProjectMember = await context.TaskTrackerProjectMembers
                .AnyAsync(m => m.ProjectId == projectId && m.EntraUserId == entraUserId && !m.IsDeleted);

            if (!isProjectMember)
            {
                throw new UnauthorizedAccessException("You do not have access to this project's tags.");
            }
        }

        private async Task EnsureCanMutateTagAsync(TaskTrackerTag tag, int entraUserId)
        {
            if (tag.ProjectId.HasValue)
            {
                await EnsureCanAccessProjectAsync(tag.ProjectId.Value, entraUserId);
                return;
            }

            if (tag.OwnerEntraUserId != entraUserId)
            {
                throw new UnauthorizedAccessException("You do not have access to this tag.");
            }
        }
    }
}
