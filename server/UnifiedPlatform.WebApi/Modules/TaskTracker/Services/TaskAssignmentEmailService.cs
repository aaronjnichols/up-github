using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface ITaskAssignmentEmailService
    {
        Task QueueAssignmentEmailsAsync(int taskId, IEnumerable<int> newAssigneeEntraUserIds, int triggeredByEntraUserId);
    }

    public class TaskAssignmentEmailService(
        UnifiedPlatformDataContext context,
        IConfigurationService configurationService,
        INotificationQueueService notificationQueueService) : ITaskAssignmentEmailService
    {
        public async Task QueueAssignmentEmailsAsync(int taskId, IEnumerable<int> newAssigneeEntraUserIds, int triggeredByEntraUserId)
        {
            var recipientIds = newAssigneeEntraUserIds
                .Distinct()
                .Where(id => id != triggeredByEntraUserId)
                .ToList();

            if (recipientIds.Count == 0)
            {
                return;
            }

            var task = await context.TaskTrackerTasks
                .Include(t => t.Project)
                .FirstOrDefaultAsync(t => t.Id == taskId && !t.IsDeleted);

            if (task?.ProjectId == null || task.Project == null)
            {
                return;
            }

            var recipients = await context.EntraUsers
                .Where(user => recipientIds.Contains(user.Id) && !user.IsDeleted && !string.IsNullOrWhiteSpace(user.Email))
                .Select(user => new
                {
                    user.Id,
                    user.Email,
                    user.DisplayName
                })
                .ToListAsync();

            if (recipients.Count == 0)
            {
                return;
            }

            var disabledRecipientIds = await context.TaskTrackerProjectNotificationSettings
                .Where(setting => setting.ProjectId == task.ProjectId.Value
                    && recipientIds.Contains(setting.EntraUserId)
                    && !setting.IsDeleted
                    && !setting.TaskAssignmentEmailEnabled)
                .Select(setting => setting.EntraUserId)
                .ToListAsync();

            var enabledRecipients = recipients
                .Where(recipient => !disabledRecipientIds.Contains(recipient.Id))
                .ToList();

            if (enabledRecipients.Count == 0)
            {
                return;
            }

            var baseUrl = configurationService.NotificationConfig.ClientAppUrl.TrimEnd('/');
            var taskUrl = $"{baseUrl}/task-tracker/projects/{task.ProjectId.Value}/tasks/{task.Id}";
            var projectName = task.Project.Name;

            foreach (var recipient in enabledRecipients)
            {
                var subject = $"Assigned to task: {task.Title}";
                var displayName = string.IsNullOrWhiteSpace(recipient.DisplayName) ? recipient.Email : recipient.DisplayName;
                var body =
                    $"<p>Hi {System.Net.WebUtility.HtmlEncode(displayName)},</p>" +
                    $"<p>You were assigned to <strong>{System.Net.WebUtility.HtmlEncode(task.Title)}</strong> in <strong>{System.Net.WebUtility.HtmlEncode(projectName)}</strong>.</p>" +
                    $"<p><a href=\"{System.Net.WebUtility.HtmlEncode(taskUrl)}\">Open task in Task Tracker</a></p>";

                await notificationQueueService.QueueEmailAsync(
                    configurationService.NotificationConfig.SystemSenderEmail,
                    subject,
                    body,
                    [recipient.Email],
                    true);
            }
        }
    }
}
