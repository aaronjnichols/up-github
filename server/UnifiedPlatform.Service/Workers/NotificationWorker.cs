using System.Data;
using System.Data.Common;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;

namespace UnifiedPlatform.Service.Workers
{
    public class NotificationWorker : BackgroundService
    {
        private const int BatchSize = 20;
        private const int MaxRetryCount = 3;
        private const string WorkerIdentifier = "NotificationWorker";
        private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(5);
        private readonly string _instanceId = $"{Environment.MachineName}-{Guid.NewGuid():N}";

        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<NotificationWorker> _logger;

        public NotificationWorker(IServiceScopeFactory scopeFactory, ILogger<NotificationWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();
                    var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                    var fileService = scope.ServiceProvider.GetRequiredService<IFileService>();

                    var notifications = await FetchAndLockBatchAsync(dbContext, stoppingToken);

                    foreach (var notification in notifications)
                    {
                        await ProcessNotificationAsync(notification, dbContext, emailService, fileService, stoppingToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Unexpected error in NotificationWorker loop");
                }

                await Task.Delay(PollInterval, stoppingToken);
            }
        }

        private async Task<List<Notification>> FetchAndLockBatchAsync(UnifiedPlatformDataContext dbContext, CancellationToken ct)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var claimedNotificationIds = await ClaimNotificationIdsAsync(dbContext, now, ct);
            if (claimedNotificationIds.Count == 0)
            {
                return [];
            }

            return await dbContext.Notifications
                .Where(n => claimedNotificationIds.Contains(n.Id))
                .Include(n => n.FileAttachments)
                .OrderByDescending(n => n.Priority)
                .ThenBy(n => n.ScheduledSendTimeUtc)
                .ThenBy(n => n.Id)
                .ToListAsync(ct);
        }

        private async Task<List<int>> ClaimNotificationIdsAsync(
            UnifiedPlatformDataContext dbContext,
            long now,
            CancellationToken ct)
        {
            if (!dbContext.Database.IsSqlServer())
            {
                return await ClaimNotificationIdsFallbackAsync(dbContext, now, ct);
            }

            var lockUntil = now + (long)LockDuration.TotalMilliseconds;
            var connection = dbContext.Database.GetDbConnection();
            var openedConnection = connection.State != ConnectionState.Open;
            if (openedConnection)
            {
                await connection.OpenAsync(ct);
            }

            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = """
DECLARE @Claimed TABLE (Id INT);
;WITH CandidateRows AS (
    SELECT TOP (@BatchSize) n.Id
    FROM dbo.Notifications AS n WITH (UPDLOCK, READPAST, ROWLOCK)
    WHERE n.IsDeleted = 0
      AND (n.Status = 'Pending' OR n.Status = 'Failed')
      AND n.Type <> @InAppType
      AND n.ScheduledSendTimeUTC <= @NowUtc
      AND (n.LockedUntilUTC IS NULL OR n.LockedUntilUTC < @NowUtc)
      AND (n.NextRetryTimeUTC IS NULL OR n.NextRetryTimeUTC <= @NowUtc)
    ORDER BY n.Priority DESC, n.ScheduledSendTimeUTC ASC, n.Id ASC
)
UPDATE n
SET n.LockedUntilUTC = @LockUntilUtc,
    n.LockedBy = @LockedBy,
    n.Status = 'Processing',
    n.ModifiedUTC = @NowUtc,
    n.ModifiedBy = @ModifiedBy
OUTPUT INSERTED.Id INTO @Claimed(Id)
FROM dbo.Notifications AS n
INNER JOIN CandidateRows AS c ON c.Id = n.Id;

SELECT Id FROM @Claimed;
""";
                if (dbContext.Database.CurrentTransaction is { } transaction)
                {
                    command.Transaction = transaction.GetDbTransaction();
                }

                AddCommandParameter(command, "@BatchSize", BatchSize);
                AddCommandParameter(command, "@InAppType", NotificationType.InApp);
                AddCommandParameter(command, "@NowUtc", now);
                AddCommandParameter(command, "@LockUntilUtc", lockUntil);
                AddCommandParameter(command, "@LockedBy", _instanceId);
                AddCommandParameter(command, "@ModifiedBy", WorkerIdentifier);

                var claimedIds = new List<int>(BatchSize);
                await using var reader = await command.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                {
                    claimedIds.Add(reader.GetInt32(0));
                }

                return claimedIds;
            }
            finally
            {
                if (openedConnection)
                {
                    await connection.CloseAsync();
                }
            }
        }

        private async Task<List<int>> ClaimNotificationIdsFallbackAsync(
            UnifiedPlatformDataContext dbContext,
            long now,
            CancellationToken ct)
        {
            var lockUntil = now + (long)LockDuration.TotalMilliseconds;
            var notifications = await dbContext.Notifications
                .Where(n => !n.IsDeleted)
                .Where(n => n.Status == "Pending" || n.Status == "Failed")
                .Where(n => n.Type != NotificationType.InApp)
                .Where(n => n.ScheduledSendTimeUtc <= now)
                .Where(n => n.LockedUntilUtc == null || n.LockedUntilUtc < now)
                .Where(n => n.NextRetryTimeUtc == null || n.NextRetryTimeUtc <= now)
                .OrderByDescending(n => n.Priority)
                .ThenBy(n => n.ScheduledSendTimeUtc)
                .ThenBy(n => n.Id)
                .Take(BatchSize)
                .ToListAsync(ct);
            foreach (var notification in notifications)
            {
                notification.LockedUntilUtc = lockUntil;
                notification.LockedBy = _instanceId;
                notification.Status = "Processing";
                notification.ModifiedUtc = now;
                notification.ModifiedBy = WorkerIdentifier;
            }

            await dbContext.SaveChangesAsync(ct);
            return notifications.Select(x => x.Id).ToList();
        }

        private static void AddCommandParameter(DbCommand command, string name, object value)
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            parameter.Value = value;
            command.Parameters.Add(parameter);
        }

        private async Task ProcessNotificationAsync(Notification notification, UnifiedPlatformDataContext dbContext,
            IEmailService emailService, IFileService fileService, CancellationToken ct)
        {
            try
            {
                switch (notification.Type)
                {
                    case NotificationType.Email:
                        await ProcessEmailAsync(notification, dbContext, emailService, fileService, ct);
                        break;
                    case NotificationType.Sms:
                        throw new NotImplementedException("SMS notifications not yet implemented");
                    case NotificationType.InApp:
                        await ProcessInAppAsync(notification, dbContext, ct);
                        return;
                    default:
                        throw new NotSupportedException($"Unknown notification type: {notification.Type}");
                }

                notification.SentTimeUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                notification.Status = "Sent";
                notification.LockedUntilUtc = null;
                notification.LockedBy = null;
                await dbContext.SaveChangesAsync(ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process notification {NotificationId}", notification.Id);
                var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                notification.RetryCount++;
                notification.ErrorMessage = ex.Message;
                notification.LockedUntilUtc = null;
                notification.LockedBy = null;
                notification.Status = notification.RetryCount >= MaxRetryCount ? "Abandoned" : "Failed";
                notification.NextRetryTimeUtc = notification.RetryCount < MaxRetryCount
                    ? now + (long)TimeSpan.FromMinutes(Math.Pow(4, notification.RetryCount)).TotalMilliseconds
                    : null;

                try
                {
                    await dbContext.SaveChangesAsync(ct);
                }
                catch (Exception saveEx)
                {
                    _logger.LogError(saveEx, "Failed to save error state for notification {NotificationId}", notification.Id);
                }
            }
        }

        private async Task ProcessEmailAsync(Notification notification, UnifiedPlatformDataContext dbContext,
            IEmailService emailService, IFileService fileService, CancellationToken ct)
        {
            // Safe JSON deserialization with validation
            if (string.IsNullOrEmpty(notification.Recipient))
            {
                throw new InvalidOperationException($"Notification {notification.Id} has no recipients");
            }

            var recipients = JsonSerializer.Deserialize<List<string>>(notification.Recipient);
            if (recipients == null || recipients.Count == 0)
            {
                throw new InvalidOperationException($"Notification {notification.Id} recipients list is empty or invalid");
            }

            // Use already-loaded FileAttachments to avoid N+1 query
            var attachmentViewModels = notification.FileAttachments
                .Select(f => new FileAttachmentViewModel
                {
                    Id = f.Id,
                    UniqueId = f.UniqueId,
                    FileName = f.FileName,
                    ContentType = f.ContentType,
                    AzureUri = f.AzureUri
                })
                .ToList();

            await emailService.SendEmailAsync(
                notification.SenderIdentifier,
                notification.Subject!,
                notification.Body,
                recipients,
                notification.IsHtml,
                attachmentViewModels);
        }

        private static async Task ProcessInAppAsync(Notification notification, UnifiedPlatformDataContext dbContext, CancellationToken ct)
        {
            if (string.IsNullOrWhiteSpace(notification.Recipient))
            {
                throw new InvalidOperationException($"Notification {notification.Id} has no recipient");
            }

            notification.Status = "Pending";
            notification.RetryCount = 0;
            notification.NextRetryTimeUtc = null;
            notification.ErrorMessage = null;
            notification.LockedUntilUtc = null;
            notification.LockedBy = null;
            await dbContext.SaveChangesAsync(ct);
        }
    }
}
