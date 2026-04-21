using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;

namespace UnifiedPlatform.Common.Services
{
    public class NotificationQueueService : INotificationQueueService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly IConfigurationService _configurationService;

        public NotificationQueueService(
            UnifiedPlatformDataContext dbContext,
            IConfigurationService configurationService)
        {
            _dbContext = dbContext;
            _configurationService = configurationService;
        }

        public async Task<int> QueueEmailAsync(
            string sender, string subject, string body, List<string> recipients,
            bool isHtml = false, long? scheduledTimeUtc = null,
            NotificationPriority priority = NotificationPriority.Normal,
            List<int>? fileAttachmentIds = null,
            string? metadata = null)
        {
            var notification = new Notification
            {
                Type = NotificationType.Email,
                SenderIdentifier = sender,
                Subject = subject,
                Body = body,
                Recipient = JsonSerializer.Serialize(recipients),
                Metadata = metadata,
                IsHtml = isHtml,
                ScheduledSendTimeUtc = scheduledTimeUtc ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Priority = (int)priority,
                Status = "Pending",
                RetryCount = 0
            };

            _dbContext.Notifications.Add(notification);
            await _dbContext.SaveChangesAsync();

            if (fileAttachmentIds?.Count > 0)
            {
                var attachments = await _dbContext.FileAttachments
                    .Where(f => fileAttachmentIds.Contains(f.Id))
                    .ToListAsync();

                foreach (var attachment in attachments)
                {
                    notification.FileAttachments.Add(attachment);
                }
                await _dbContext.SaveChangesAsync();
            }

            return notification.Id;
        }

        public async Task<int> QueueSmsAsync(
            string senderPhone, string body, List<string> recipientPhones,
            long? scheduledTimeUtc = null, NotificationPriority priority = NotificationPriority.Normal)
        {
            var notification = new Notification
            {
                Type = NotificationType.Sms,
                SenderIdentifier = senderPhone,
                Body = body,
                Recipient = JsonSerializer.Serialize(recipientPhones),
                ScheduledSendTimeUtc = scheduledTimeUtc ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Priority = (int)priority,
                Status = "Pending",
                RetryCount = 0
            };

            _dbContext.Notifications.Add(notification);
            await _dbContext.SaveChangesAsync();

            return notification.Id;
        }

        public async Task<int> QueueInAppAsync(
            string title, string body, string recipientUsername,
            InAppNotificationType notificationType = InAppNotificationType.Info,
            long? scheduledTimeUtc = null, NotificationPriority priority = NotificationPriority.Normal)
        {
            var toastType = notificationType switch
            {
                InAppNotificationType.Success => "success",
                InAppNotificationType.Warning => "warning",
                InAppNotificationType.Error => "error",
                _ => "info"
            };

            var notification = new Notification
            {
                Type = NotificationType.InApp,
                SenderIdentifier = _configurationService.NotificationConfig.InAppSenderIdentifier,
                Subject = title,
                Body = body,
                Recipient = recipientUsername,
                Metadata = JsonSerializer.Serialize(new { toastType }),
                ScheduledSendTimeUtc = scheduledTimeUtc ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                Priority = (int)priority,
                Status = "Pending",
                RetryCount = 0
            };

            _dbContext.Notifications.Add(notification);
            await _dbContext.SaveChangesAsync();

            return notification.Id;
        }
    }
}
