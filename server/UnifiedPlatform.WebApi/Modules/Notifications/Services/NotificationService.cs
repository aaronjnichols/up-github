using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.WebApi.Modules.Notifications.ViewModels;
using HubNotificationType = UnifiedPlatform.WebApi.Services.NotificationType;
using IHubNotificationService = UnifiedPlatform.WebApi.Services.INotificationService;

namespace UnifiedPlatform.WebApi.Modules.Notifications.Services
{
    public class NotificationService : INotificationService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly INotificationQueueService _notificationQueueService;
        private readonly IConfigurationService _configurationService;
        private readonly IEntraUserService _entraUserService;
        private readonly IHubNotificationService _hubNotificationService;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(
            UnifiedPlatformDataContext dbContext,
            INotificationQueueService notificationQueueService,
            IConfigurationService configurationService,
            IEntraUserService entraUserService,
            IHubNotificationService hubNotificationService,
            ILogger<NotificationService> logger)
        {
            _dbContext = dbContext;
            _notificationQueueService = notificationQueueService;
            _configurationService = configurationService;
            _entraUserService = entraUserService;
            _hubNotificationService = hubNotificationService;
            _logger = logger;
        }

        /// <inheritdoc />
        public async Task<List<InAppNotificationViewModel>> GetPendingInAppNotificationsAsync(string username)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var notifications = await _dbContext.Notifications
                .Where(n => n.Recipient == username)
                .Where(n => !n.IsDeleted)
                .Where(n => n.Type == NotificationType.InApp)
                .Where(n => n.Status == "Pending")
                .Where(n => n.ScheduledSendTimeUtc <= now)
                .OrderByDescending(n => n.Priority)
                .ThenBy(n => n.CreatedUtc)
                .ToListAsync();

            var viewModels = new List<InAppNotificationViewModel>();
            foreach (var notification in notifications)
            {
                notification.Status = "Sent";
                notification.SentTimeUtc = now;

                var toastType = "info";
                if (!string.IsNullOrEmpty(notification.Metadata))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(notification.Metadata);
                        if (doc.RootElement.TryGetProperty("toastType", out var toastTypeElement))
                        {
                            toastType = toastTypeElement.GetString() ?? "info";
                        }
                    }
                    catch
                    {
                    }
                }

                viewModels.Add(new InAppNotificationViewModel
                {
                    Id = notification.Id,
                    Title = notification.Subject ?? string.Empty,
                    Body = notification.Body,
                    ToastType = toastType,
                    CreatedUtc = notification.CreatedUtc
                });
            }

            await _dbContext.SaveChangesAsync();

            return viewModels;
        }

        /// <inheritdoc />
        public async Task<int> GetUnreadInAppNotificationCountAsync(string username)
        {
            return await _dbContext.Notifications
                .Where(n => n.Recipient == username)
                .Where(n => !n.IsDeleted)
                .Where(n => n.Type == NotificationType.InApp)
                .Where(n => n.ReadTimeUtc == null)
                .CountAsync();
        }

        /// <inheritdoc />
        public async Task MarkAsReadAsync(int notificationId, string username)
        {
            var notification = await _dbContext.Notifications
                .Where(n => n.Recipient == username)
                .Where(n => n.Id == notificationId)
                .Where(n => !n.IsDeleted)
                .Where(n => n.Type == NotificationType.InApp)
                .FirstOrDefaultAsync();

            if (notification != null)
            {
                notification.ReadTimeUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                await _dbContext.SaveChangesAsync();
            }
        }

        /// <inheritdoc />
        public async Task<List<NotificationFullViewModel>> GetNotificationsBetweenDatesAsync(long startTimeUTC, long endTimeUTC)
        {
            var notifications = await _dbContext.Notifications
                .Where(n => !n.IsDeleted)
                .Where(n => n.CreatedUtc >= startTimeUTC && n.CreatedUtc <= endTimeUTC)
                .OrderByDescending(n => n.CreatedUtc)
                .ToListAsync();

            var viewModels = notifications.Select(n => new NotificationFullViewModel
            {
                Id = n.Id,
                Type = n.Type,
                SenderIdentifier = n.SenderIdentifier,
                Recipient = n.Recipient,
                Subject = n.Subject,
                Body = n.Body,
                IsHtml = n.IsHtml,
                Metadata = n.Metadata,
                Priority = n.Priority,
                ScheduledSendTimeUtc = n.ScheduledSendTimeUtc,
                SentTimeUtc = n.SentTimeUtc,
                ReadTimeUtc = n.ReadTimeUtc,
                Status = n.Status,
                RetryCount = n.RetryCount,
                NextRetryTimeUtc = n.NextRetryTimeUtc,
                LockedUntilUtc = n.LockedUntilUtc,
                LockedBy = n.LockedBy,
                ErrorMessage = n.ErrorMessage,
                CreatedUtc = n.CreatedUtc,
                CreatedBy = n.CreatedBy,
                ModifiedUtc = n.ModifiedUtc,
                ModifiedBy = n.ModifiedBy
            }).ToList();

            return viewModels;
        }

        /// <inheritdoc />
        public async Task<List<NotificationFullViewModel>> GetUserNotificationsBetweenDatesAsync(string username, long startTimeUTC, long endTimeUTC)
        {
            var notifications = await _dbContext.Notifications
                .Where(n => n.Recipient == username)
                .Where(n => !n.IsDeleted)
                .Where(n => n.CreatedUtc >= startTimeUTC && n.CreatedUtc <= endTimeUTC)
                .OrderByDescending(n => n.CreatedUtc)
                .ToListAsync();

            var viewModels = notifications.Select(n => new NotificationFullViewModel
            {
                Id = n.Id,
                Type = n.Type,
                SenderIdentifier = n.SenderIdentifier,
                Recipient = n.Recipient,
                Subject = n.Subject,
                Body = n.Body,
                IsHtml = n.IsHtml,
                Metadata = n.Metadata,
                Priority = n.Priority,
                ScheduledSendTimeUtc = n.ScheduledSendTimeUtc,
                SentTimeUtc = n.SentTimeUtc,
                ReadTimeUtc = n.ReadTimeUtc,
                Status = n.Status,
                RetryCount = n.RetryCount,
                NextRetryTimeUtc = n.NextRetryTimeUtc,
                LockedUntilUtc = n.LockedUntilUtc,
                LockedBy = n.LockedBy,
                ErrorMessage = n.ErrorMessage,
                CreatedUtc = n.CreatedUtc,
                CreatedBy = n.CreatedBy,
                ModifiedUtc = n.ModifiedUtc,
                ModifiedBy = n.ModifiedBy
            }).ToList();

            return viewModels;
        }

        /// <inheritdoc />
        public async Task CreateNotificationAsync(CreateNotificationRequest request)
        {
            var recipient = request.Recipient;

            if (request.Channel == NotificationType.Email)
            {
                // If it doesn't look like an email, try to resolve it from EntraUsers
                if (!recipient.Contains("@"))
                {
                    _logger.LogInformation("Attempting to resolve recipient: {Recipient}", recipient);
                    var resolvedEmail = await _entraUserService.ResolveEmailAsync(recipient);

                    if (!string.IsNullOrEmpty(resolvedEmail))
                    {
                        var oldRecipient = recipient;
                        recipient = resolvedEmail;
                        _logger.LogInformation("Resolved recipient {Old} to {New}", oldRecipient, recipient);
                    }
                    else
                    {
                        _logger.LogWarning("Failed to resolve recipient {Recipient} to an email address", recipient);
                    }
                }

                await _notificationQueueService.QueueEmailAsync(
                    _configurationService.NotificationConfig.SystemSenderEmail,
                    request.Title,
                    request.Body,
                    new List<string> { recipient },
                    request.IsHtml,
                    request.ScheduledTimeUtc,
                    request.Priority);
            }
            else
            {
                await _notificationQueueService.QueueInAppAsync(
                    request.Title,
                    request.Body,
                    recipient,
                    request.Type,
                    request.ScheduledTimeUtc,
                    request.Priority);

                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (!request.ScheduledTimeUtc.HasValue || request.ScheduledTimeUtc.Value <= now)
                {
                    try
                    {
                        await _hubNotificationService.SendToUserAsync(
                            recipient,
                            request.Title,
                            request.Body,
                            ToHubNotificationType(request.Type));
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to send in-app notification hub event to {Recipient}", recipient);
                    }
                }
            }
        }

        private static HubNotificationType ToHubNotificationType(InAppNotificationType type)
        {
            return type switch
            {
                InAppNotificationType.Success => HubNotificationType.Success,
                InAppNotificationType.Warning => HubNotificationType.Warning,
                InAppNotificationType.Error => HubNotificationType.Error,
                _ => HubNotificationType.Info
            };
        }
    }
}
