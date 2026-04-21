using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;

namespace UnifiedPlatform.Service.Workers
{
    public class ScheduledEmailWorker : BackgroundService
    {
        private const int ClaimBatchSize = 50;
        private const int MaxConsecutiveFailures = 5;
        private const string WorkerIdentifier = "ScheduledEmailWorker";
        private static readonly TimeSpan DefaultClaimWindow = TimeSpan.FromMinutes(5);
        private static readonly TimeSpan DefaultPollInterval = TimeSpan.FromMinutes(1);
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ScheduledEmailWorker> _logger;
        private readonly TimeSpan _claimWindow;
        private readonly TimeSpan _claimRenewalInterval;
        private readonly TimeSpan _pollInterval;

        public ScheduledEmailWorker(IServiceScopeFactory scopeFactory, ILogger<ScheduledEmailWorker> logger)
            : this(scopeFactory, logger, DefaultClaimWindow, null, DefaultPollInterval)
        {
        }

        public ScheduledEmailWorker(
            IServiceScopeFactory scopeFactory,
            ILogger<ScheduledEmailWorker> logger,
            TimeSpan claimWindow,
            TimeSpan? claimRenewalInterval,
            TimeSpan pollInterval)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _claimWindow = claimWindow > TimeSpan.Zero ? claimWindow : DefaultClaimWindow;
            _pollInterval = pollInterval > TimeSpan.Zero ? pollInterval : DefaultPollInterval;

            var defaultRenewalInterval = TimeSpan.FromTicks(Math.Max(1, _claimWindow.Ticks / 2));
            _claimRenewalInterval = claimRenewalInterval.HasValue &&
                claimRenewalInterval.Value > TimeSpan.Zero &&
                claimRenewalInterval.Value < _claimWindow
                ? claimRenewalInterval.Value
                : defaultRenewalInterval;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await ProcessDueSubscriptionsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in ScheduledEmailWorker");
                }
                await Task.Delay(_pollInterval, stoppingToken);
            }
        }

        private async Task ProcessDueSubscriptionsAsync(CancellationToken ct)
        {
            var claimedSubscriptionIds = await ClaimDueSubscriptionIdsAsync(ct);

            foreach (var subscriptionId in claimedSubscriptionIds)
            {
                await ProcessClaimedSubscriptionAsync(subscriptionId, ct);
            }
        }

        private async Task<List<int>> ClaimDueSubscriptionIdsAsync(CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var claimUntilUtc = now + (long)_claimWindow.TotalMilliseconds;

            if (dbContext.Database.IsSqlServer())
            {
                await using var transaction = dbContext.Database.IsRelational()
                    ? await dbContext.Database.BeginTransactionAsync(ct)
                    : null;
                var claimedIds = await dbContext.Database
                    .SqlQueryRaw<int>(
                        """
                        SELECT TOP ({0}) CAST([Id] AS int) AS [Value]
                        FROM [dbo].[EmailSubscriptions] WITH (UPDLOCK, READPAST, ROWLOCK)
                        WHERE [IsDeleted] = 0
                          AND [IsActive] = 1
                          AND [NextExecutionUtc] IS NOT NULL
                          AND [NextExecutionUtc] <= {1}
                        ORDER BY [NextExecutionUtc], [Id]
                        """,
                        ClaimBatchSize,
                        now)
                    .ToListAsync(ct);

                if (claimedIds.Count == 0)
                {
                    if (transaction != null)
                    {
                        await transaction.CommitAsync(ct);
                    }
                    return claimedIds;
                }

                await dbContext.EmailSubscriptions
                    .Where(x => claimedIds.Contains(x.Id))
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(x => x.NextExecutionUtc, claimUntilUtc)
                            .SetProperty(x => x.ModifiedUtc, now)
                            .SetProperty(x => x.ModifiedBy, WorkerIdentifier),
                        ct);

                if (transaction != null)
                {
                    await transaction.CommitAsync(ct);
                }
                return claimedIds;
            }

            var dueSubscriptions = await dbContext.EmailSubscriptions
                .Where(s => !s.IsDeleted && s.IsActive && s.NextExecutionUtc != null && s.NextExecutionUtc <= now)
                .OrderBy(s => s.NextExecutionUtc)
                .ThenBy(s => s.Id)
                .Take(ClaimBatchSize)
                .ToListAsync(ct);

            foreach (var subscription in dueSubscriptions)
            {
                subscription.NextExecutionUtc = claimUntilUtc;
                subscription.ModifiedUtc = now;
                subscription.ModifiedBy = WorkerIdentifier;
            }

            await dbContext.SaveChangesAsync(ct);
            return dueSubscriptions.Select(x => x.Id).ToList();
        }

        private async Task ProcessClaimedSubscriptionAsync(int subscriptionId, CancellationToken ct)
        {
            using var scope = _scopeFactory.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();
            var notificationQueue = scope.ServiceProvider.GetRequiredService<INotificationQueueService>();
            var configService = scope.ServiceProvider.GetRequiredService<IConfigurationService>();
            var generators = scope.ServiceProvider.GetServices<ISubscriptionReportGenerator>();
            var generatorMap = generators.ToDictionary(g => g.ModuleCode, StringComparer.OrdinalIgnoreCase);
            var subscription = await dbContext.EmailSubscriptions
                .FirstOrDefaultAsync(x => x.Id == subscriptionId && !x.IsDeleted, ct);

            if (subscription == null || !subscription.IsActive)
            {
                return;
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await using var claimRenewal = StartClaimRenewal(subscription, ct);

            try
            {
                if (!generatorMap.TryGetValue(subscription.ModuleCode, out var generator))
                {
                    throw new InvalidOperationException(
                        $"No subscription report generator registered for module '{subscription.ModuleCode}'.");
                }

                var report = await generator.GenerateReportAsync(
                    subscription.FilterConfigJson,
                    subscription.RollingWindowDays,
                    subscription.SubscriberDisplayName,
                    subscription.TimeZoneId,
                    now);

                await using var transaction = dbContext.Database.IsRelational()
                    ? await dbContext.Database.BeginTransactionAsync(ct)
                    : null;

                if (report.MatchingRecordCount > 0)
                {
                    await notificationQueue.QueueEmailAsync(
                        configService.NotificationConfig.SystemSenderEmail,
                        string.IsNullOrWhiteSpace(report.Subject) ? subscription.Subject : report.Subject,
                        report.HtmlBody,
                        [subscription.SubscriberEmail],
                        isHtml: true);
                }

                var nextExecutionUtc = ScheduleCalculator.CalculateNextExecutionUtc(
                    subscription.ScheduleConfigJson,
                    subscription.TimeZoneId,
                    now);
                if (!nextExecutionUtc.HasValue)
                {
                    subscription.ConsecutiveFailures++;
                    subscription.LastErrorMessage = "Unable to calculate next execution time for the stored schedule and timezone.";
                    subscription.LastExecutionUtc = now;
                    subscription.IsActive = false;
                    subscription.NextExecutionUtc = null;
                    subscription.ModifiedUtc = now;
                    subscription.ModifiedBy = WorkerIdentifier;

                    await dbContext.SaveChangesAsync(ct);
                    if (transaction != null)
                    {
                        await transaction.CommitAsync(ct);
                    }

                    _logger.LogError(
                        "Disabling subscription {SubscriptionId} because the next execution time could not be calculated from the stored schedule.",
                        subscription.Id);
                    return;
                }

                subscription.LastExecutionUtc = now;
                subscription.ConsecutiveFailures = 0;
                subscription.LastErrorMessage = null;
                subscription.NextExecutionUtc = nextExecutionUtc.Value;
                subscription.ModifiedUtc = now;
                subscription.ModifiedBy = WorkerIdentifier;

                await dbContext.SaveChangesAsync(ct);
                if (transaction != null)
                {
                    await transaction.CommitAsync(ct);
                }
            }
            catch (Exception ex)
            {
                subscription.ConsecutiveFailures++;
                subscription.LastErrorMessage = ex.Message;
                subscription.LastExecutionUtc = now;
                subscription.ModifiedUtc = now;
                subscription.ModifiedBy = WorkerIdentifier;

                if (subscription.ConsecutiveFailures >= MaxConsecutiveFailures)
                {
                    subscription.IsActive = false;
                    subscription.NextExecutionUtc = null;
                }
                else
                {
                    subscription.NextExecutionUtc = now + (long)GetRetryDelay(subscription.ConsecutiveFailures).TotalMilliseconds;
                }

                await dbContext.SaveChangesAsync(ct);
                _logger.LogError(ex, "Error processing subscription {SubscriptionId}", subscription.Id);
            }
        }

        private ClaimRenewalHandle StartClaimRenewal(EmailSubscription subscription, CancellationToken ct)
        {
            return subscription.NextExecutionUtc.HasValue
                ? new ClaimRenewalHandle(this, subscription.Id, subscription.NextExecutionUtc.Value, ct)
                : ClaimRenewalHandle.Noop;
        }

        private async Task MaintainClaimAsync(int subscriptionId, long expectedNextExecutionUtc, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    await Task.Delay(_claimRenewalInterval, ct);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                try
                {
                    var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    var renewedClaimUntilUtc = now + (long)_claimWindow.TotalMilliseconds;

                    using var scope = _scopeFactory.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<UnifiedPlatformDataContext>();
                    int updatedCount;
                    if (dbContext.Database.IsRelational())
                    {
                        updatedCount = await dbContext.EmailSubscriptions
                            .Where(x =>
                                x.Id == subscriptionId &&
                                !x.IsDeleted &&
                                x.IsActive &&
                                x.NextExecutionUtc.HasValue &&
                                x.NextExecutionUtc.Value == expectedNextExecutionUtc)
                            .ExecuteUpdateAsync(
                                setters => setters
                                    .SetProperty(x => x.NextExecutionUtc, renewedClaimUntilUtc)
                                    .SetProperty(x => x.ModifiedUtc, now)
                                    .SetProperty(x => x.ModifiedBy, WorkerIdentifier),
                                ct);
                    }
                    else
                    {
                        var subscription = await dbContext.EmailSubscriptions
                            .FirstOrDefaultAsync(
                                x =>
                                    x.Id == subscriptionId &&
                                    !x.IsDeleted &&
                                    x.IsActive &&
                                    x.NextExecutionUtc.HasValue &&
                                    x.NextExecutionUtc.Value == expectedNextExecutionUtc,
                                ct);

                        if (subscription == null)
                        {
                            return;
                        }

                        subscription.NextExecutionUtc = renewedClaimUntilUtc;
                        subscription.ModifiedUtc = now;
                        subscription.ModifiedBy = WorkerIdentifier;
                        await dbContext.SaveChangesAsync(ct);
                        updatedCount = 1;
                    }

                    if (updatedCount == 0)
                    {
                        return;
                    }

                    expectedNextExecutionUtc = renewedClaimUntilUtc;
                }
                catch (OperationCanceledException)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        ex,
                        "Error renewing claim lease for subscription {SubscriptionId}",
                        subscriptionId);
                }
            }
        }

        private static TimeSpan GetRetryDelay(int consecutiveFailures)
        {
            var minutes = Math.Min(60, 5 * (int)Math.Pow(2, Math.Max(0, consecutiveFailures - 1)));
            return TimeSpan.FromMinutes(minutes);
        }

        private sealed class ClaimRenewalHandle : IAsyncDisposable
        {
            public static readonly ClaimRenewalHandle Noop = new();

            private readonly CancellationTokenSource? _cts;
            private readonly Task? _renewalTask;

            private ClaimRenewalHandle()
            {
            }

            public ClaimRenewalHandle(
                ScheduledEmailWorker worker,
                int subscriptionId,
                long expectedNextExecutionUtc,
                CancellationToken cancellationToken)
            {
                _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                _renewalTask = worker.MaintainClaimAsync(subscriptionId, expectedNextExecutionUtc, _cts.Token);
            }

            public async ValueTask DisposeAsync()
            {
                if (_cts == null || _renewalTask == null)
                {
                    return;
                }

                _cts.Cancel();

                try
                {
                    await _renewalTask;
                }
                catch (OperationCanceledException)
                {
                }
                finally
                {
                    _cts.Dispose();
                }
            }
        }
    }
}
