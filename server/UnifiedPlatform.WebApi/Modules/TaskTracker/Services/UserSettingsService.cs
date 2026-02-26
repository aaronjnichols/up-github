using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TaskTrackerSchema;
using UnifiedPlatform.WebApi.Modules.TaskTracker.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface IUserSettingsService
    {
        Task<UserSettingsViewModel> GetSettingsAsync();
        Task<UserSettingsViewModel> UpdateSettingsAsync(UserSettingsViewModel model);
    }

    public class UserSettingsService(
        UnifiedPlatformDataContext context,
        ICurrentUserService currentUserService,
        IUserService userService,
        IEntraUserService entraUserService) : IUserSettingsService
    {
        public async Task<UserSettingsViewModel> GetSettingsAsync()
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            var settings = await context.TaskTrackerUserSettings
                .FirstOrDefaultAsync(s => s.EntraUserId == entraUserId);

            if (settings == null)
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                settings = new TaskTrackerUserSetting
                {
                    EntraUserId = entraUserId,
                    SubTasksEnabled = false,
                    HideSubTasksInBoard = false,
                    CreatedUtc = now,
                    ModifiedUtc = now
                };
                context.TaskTrackerUserSettings.Add(settings);
                await context.SaveChangesAsync();
            }

            return new UserSettingsViewModel
            {
                SubTasksEnabled = settings.SubTasksEnabled,
                HideSubTasksInBoard = settings.HideSubTasksInBoard
            };
        }

        public async Task<UserSettingsViewModel> UpdateSettingsAsync(UserSettingsViewModel model)
        {
            var entraUserId = await GetCurrentEntraUserIdAsync();
            var settings = await context.TaskTrackerUserSettings
                .FirstOrDefaultAsync(s => s.EntraUserId == entraUserId);

            if (settings == null)
            {
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                settings = new TaskTrackerUserSetting
                {
                    EntraUserId = entraUserId,
                    SubTasksEnabled = model.SubTasksEnabled,
                    HideSubTasksInBoard = model.HideSubTasksInBoard,
                    CreatedUtc = now,
                    ModifiedUtc = now
                };
                context.TaskTrackerUserSettings.Add(settings);
            }
            else
            {
                settings.SubTasksEnabled = model.SubTasksEnabled;
                settings.HideSubTasksInBoard = model.HideSubTasksInBoard;
                settings.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }

            await context.SaveChangesAsync();

            return new UserSettingsViewModel
            {
                SubTasksEnabled = settings.SubTasksEnabled,
                HideSubTasksInBoard = settings.HideSubTasksInBoard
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
    }
}
