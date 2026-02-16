using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;

namespace UnifiedPlatform.Service.Workers
{
    /// <summary>
    /// Background worker that periodically synchronizes EntraUser records with Microsoft Entra ID.
    /// Runs every 4 hours to refresh user details from Microsoft Graph API.
    /// </summary>
    public class EntraUserSyncWorker : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IConfigurationService _configurationService;
        private readonly ILogger<EntraUserSyncWorker> _logger;
        private int _consecutiveFailures;

        private int BatchSize => _configurationService.EntraUserConfig.BatchSize;
        private TimeSpan SyncInterval => TimeSpan.FromHours(_configurationService.EntraUserConfig.SyncIntervalHours);
        private TimeSpan StartupDelay => TimeSpan.FromSeconds(_configurationService.EntraUserConfig.StartupDelaySeconds);
        private TimeSpan MaxBackoffDelay => TimeSpan.FromHours(_configurationService.EntraUserConfig.MaxBackoffDelayHours);

        public EntraUserSyncWorker(IServiceScopeFactory scopeFactory, IConfigurationService configurationService, ILogger<EntraUserSyncWorker> logger)
        {
            _scopeFactory = scopeFactory;
            _configurationService = configurationService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("EntraUserSyncWorker starting. Will sync every {Interval}", SyncInterval);

            // Delay before first run to allow application to fully start
            await Task.Delay(StartupDelay, stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await SyncUsersAsync(stoppingToken);
                    _consecutiveFailures = 0; // Reset on success

                    await Task.Delay(SyncInterval, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    // Graceful shutdown - exit the loop
                    break;
                }
                catch (Exception ex)
                {
                    _consecutiveFailures++;
                    var backoffDelay = CalculateBackoffDelay(_consecutiveFailures);
                    _logger.LogError(ex, "Unexpected error in EntraUserSyncWorker (attempt {Attempt}). Retrying after {Backoff}.",
                        _consecutiveFailures, backoffDelay);

                    try
                    {
                        await Task.Delay(backoffDelay, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        break;
                    }
                }
            }

            _logger.LogInformation("EntraUserSyncWorker stopped");
        }

        private TimeSpan CalculateBackoffDelay(int consecutiveFailures)
        {
            // Exponential backoff: 5min, 10min, 20min, 40min, 60min (max)
            var delay = TimeSpan.FromMinutes(5 * Math.Pow(2, consecutiveFailures - 1));
            return delay < MaxBackoffDelay ? delay : MaxBackoffDelay;
        }

        private async Task SyncUsersAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Starting EntraUser synchronization");

            var stats = new SyncStatistics();
            var startTime = DateTime.UtcNow;

            try
            {
                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();
                var entraUserService = scope.ServiceProvider.GetRequiredService<IEntraUserService>();

                // Fetch all non-deleted users count
                var totalUsers = await dbContext.EntraUsers
                    .Where(u => !u.IsDeleted)
                    .CountAsync(stoppingToken);

                stats.TotalUsers = totalUsers;
                _logger.LogInformation("Found {TotalUsers} users to sync", totalUsers);

                // Use keyset pagination to avoid race conditions with Skip/Take
                var lastProcessedId = 0;
                var batchNumber = 0;

                while (true)
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    var batch = await dbContext.EntraUsers
                        .Where(u => !u.IsDeleted && u.Id > lastProcessedId)
                        .OrderBy(u => u.Id)
                        .Take(BatchSize)
                        .Select(u => u.Id)
                        .ToListAsync(stoppingToken);

                    if (batch.Count == 0)
                        break;

                    batchNumber++;
                    lastProcessedId = batch.Max();
                    _logger.LogDebug("Processing batch {BatchNumber} with {BatchSize} users", batchNumber, batch.Count);

                    foreach (var userId in batch)
                    {
                        try
                        {
                            var success = await entraUserService.RefreshUserFromGraphAsync(userId, stoppingToken);
                            if (success)
                            {
                                stats.UsersRefreshed++;
                            }
                            else
                            {
                                stats.Failures++;
                                _logger.LogWarning("Failed to refresh user {UserId} from Graph - user not found or no data", userId);
                            }
                        }
                        catch (Exception ex)
                        {
                            stats.Failures++;
                            _logger.LogWarning(ex, "Failed to refresh user {UserId} from Graph", userId);
                        }
                    }
                }

                var totalUsersMissingPhotos = await dbContext.EntraUsers
                    .Where(u => !u.IsDeleted)
                    .Where(u => u.LastSyncedUtc > 0)
                    .Where(u => u.PhotoBlobUri == null)
                    .CountAsync(stoppingToken);

                _logger.LogInformation("Syncing photos for {PhotoCount} users without photos", totalUsersMissingPhotos);

                var lastPhotoProcessedId = 0;
                while (true)
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    var usersToSyncPhotos = await dbContext.EntraUsers
                        .Where(u => !u.IsDeleted)
                        .Where(u => u.LastSyncedUtc > 0)
                        .Where(u => u.PhotoBlobUri == null)
                        .Where(u => u.Id > lastPhotoProcessedId)
                        .OrderBy(u => u.Id)
                        .Take(BatchSize)
                        .Select(u => u.Id)
                        .ToListAsync(stoppingToken);

                    if (usersToSyncPhotos.Count == 0)
                    {
                        break;
                    }

                    lastPhotoProcessedId = usersToSyncPhotos.Max();

                    foreach (var userId in usersToSyncPhotos)
                    {
                        try
                        {
                            var success = await entraUserService.SyncUserPhotoAsync(userId, stoppingToken);
                            if (success)
                            {
                                stats.PhotosSynced++;
                            }
                            else
                            {
                                stats.PhotoFailures++;
                                _logger.LogWarning("Failed to sync photo for user {UserId} - photo not available", userId);
                            }
                        }
                        catch (Exception ex)
                        {
                            stats.PhotoFailures++;
                            _logger.LogWarning(ex, "Failed to sync photo for user {UserId}", userId);
                        }
                    }
                }

                stats.UpdatesMade = stats.UsersRefreshed + stats.PhotosSynced;
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("EntraUserSyncWorker sync cancelled");
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fatal error during EntraUser synchronization");
                stats.FatalErrors = 1;
                throw;
            }
            finally
            {
                var elapsed = DateTime.UtcNow - startTime;
                _logger.LogInformation(
                    "EntraUser synchronization completed in {ElapsedSeconds:F2}s. Total: {TotalUsers}, Refreshed: {UsersRefreshed}, PhotosSynced: {PhotosSynced}, Failures: {Failures}, PhotoFailures: {PhotoFailures}, FatalErrors: {FatalErrors}",
                    elapsed.TotalSeconds,
                    stats.TotalUsers,
                    stats.UsersRefreshed,
                    stats.PhotosSynced,
                    stats.Failures,
                    stats.PhotoFailures,
                    stats.FatalErrors);
            }
        }

        private class SyncStatistics
        {
            public int TotalUsers { get; set; }
            public int UsersRefreshed { get; set; }
            public int PhotosSynced { get; set; }
            public int Failures { get; set; }
            public int PhotoFailures { get; set; }
            public int FatalErrors { get; set; }
            public int UpdatesMade { get; set; }
        }
    }
}
