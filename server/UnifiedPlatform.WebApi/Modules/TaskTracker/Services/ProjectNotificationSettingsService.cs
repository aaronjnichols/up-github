using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface IProjectNotificationSettingsService
    {
        Task<ProjectNotificationSettingsViewModel> GetSettingsAsync(int projectId);
        Task<ProjectNotificationSettingsViewModel> UpdateSettingsAsync(int projectId, ProjectNotificationSettingsViewModel model);
    }

    public class ProjectNotificationSettingsService(
        UnifiedPlatformDataContext context,
        ICurrentUserService currentUserService,
        IUserService userService,
        IEntraUserService entraUserService) : IProjectNotificationSettingsService
    {
        public async Task<ProjectNotificationSettingsViewModel> GetSettingsAsync(int projectId)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            await EnsureProjectMembershipAsync(projectId, entraUserId);

            var settings = await context.TaskTrackerProjectNotificationSettings
                .FirstOrDefaultAsync(s => s.ProjectId == projectId && s.EntraUserId == entraUserId && !s.IsDeleted);

            return new ProjectNotificationSettingsViewModel
            {
                TaskAssignmentEmailEnabled = settings?.TaskAssignmentEmailEnabled ?? true
            };
        }

        public async Task<ProjectNotificationSettingsViewModel> UpdateSettingsAsync(int projectId, ProjectNotificationSettingsViewModel model)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            var currentUser = currentUserService.GetCurrentUser() ?? "Unknown";
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await EnsureProjectMembershipAsync(projectId, entraUserId);

            var settings = await context.TaskTrackerProjectNotificationSettings
                .FirstOrDefaultAsync(s => s.ProjectId == projectId && s.EntraUserId == entraUserId);

            if (settings == null)
            {
                settings = new TaskTrackerProjectNotificationSetting
                {
                    ProjectId = projectId,
                    EntraUserId = entraUserId,
                    TaskAssignmentEmailEnabled = model.TaskAssignmentEmailEnabled,
                    CreatedUtc = now,
                    CreatedBy = currentUser,
                    ModifiedUtc = now,
                    ModifiedBy = currentUser,
                    IsDeleted = false
                };
                context.TaskTrackerProjectNotificationSettings.Add(settings);
            }
            else
            {
                settings.TaskAssignmentEmailEnabled = model.TaskAssignmentEmailEnabled;
                settings.ModifiedUtc = now;
                settings.ModifiedBy = currentUser;
                settings.IsDeleted = false;
            }

            await context.SaveChangesAsync();

            return new ProjectNotificationSettingsViewModel
            {
                TaskAssignmentEmailEnabled = settings.TaskAssignmentEmailEnabled
            };
        }

        private async Task EnsureProjectMembershipAsync(int projectId, int entraUserId)
        {
            var isMember = await context.TaskTrackerProjectMembers
                .AnyAsync(m => m.ProjectId == projectId && m.EntraUserId == entraUserId && !m.IsDeleted);

            if (!isMember)
            {
                throw new UnauthorizedAccessException("You do not have access to this project.");
            }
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
    }
}
