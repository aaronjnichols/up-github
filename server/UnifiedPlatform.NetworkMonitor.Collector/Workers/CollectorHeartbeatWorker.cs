using Microsoft.Extensions.Options;
using UnifiedPlatform.NetworkMonitor.Collector.Configuration;
using UnifiedPlatform.NetworkMonitor.Collector.Models;
using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;

namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public class CollectorHeartbeatWorker : BackgroundService
{
    private readonly ILogger<CollectorHeartbeatWorker> _logger;
    private readonly ICollectorIdentityStore _collectorIdentityStore;
    private readonly INetworkMonitorApiClient _networkMonitorApiClient;
    private readonly ICollectorMachineInfoProvider _machineInfoProvider;
    private readonly ICollectorDelayStrategy _collectorDelayStrategy;
    private readonly IOptionsMonitor<NetworkMonitorCollectorOptions> _optionsMonitor;

    public CollectorHeartbeatWorker(
        ILogger<CollectorHeartbeatWorker> logger,
        ICollectorIdentityStore collectorIdentityStore,
        INetworkMonitorApiClient networkMonitorApiClient,
        ICollectorMachineInfoProvider machineInfoProvider,
        ICollectorDelayStrategy collectorDelayStrategy,
        IOptionsMonitor<NetworkMonitorCollectorOptions> optionsMonitor)
    {
        _logger = logger;
        _collectorIdentityStore = collectorIdentityStore;
        _networkMonitorApiClient = networkMonitorApiClient;
        _machineInfoProvider = machineInfoProvider;
        _collectorDelayStrategy = collectorDelayStrategy;
        _optionsMonitor = optionsMonitor;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Network Monitor collector starting");

        var localState = await _collectorIdentityStore.GetOrCreateStateAsync(stoppingToken);
        var consecutiveFailureCount = 0;
        var hasLoggedHeartbeatRecovery = false;
        var hasLoggedFirstHeartbeat = false;

        localState = await EnsureRegisteredAsync(localState, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var options = _optionsMonitor.CurrentValue;
                var collectorToken = localState.CollectorToken;

                if (string.IsNullOrEmpty(collectorToken))
                {
                    _logger.LogWarning("Collector token is missing, re-registering");
                    localState = await EnsureRegisteredAsync(localState, stoppingToken);
                    collectorToken = localState.CollectorToken;
                }

                var heartbeatResponse = await _networkMonitorApiClient.SendHeartbeatAsync(
                    new CollectorHeartbeatRequest
                    {
                        CollectorIdentifier = localState.CollectorIdentifier,
                        HeartbeatId = Guid.NewGuid(),
                        CollectorHeartbeatUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                        DisplayName = _machineInfoProvider.GetDisplayName(),
                        HostName = _machineInfoProvider.GetHostName(),
                        CollectorVersion = _machineInfoProvider.GetCollectorVersion(),
                        HeartbeatIntervalSeconds = Math.Max(1, options.HeartbeatIntervalSeconds)
                    },
                    collectorToken!,
                    stoppingToken);

                if (!hasLoggedFirstHeartbeat)
                {
                    _logger.LogInformation("Collector heartbeat accepted for {CollectorIdentifier}", localState.CollectorIdentifier);
                    hasLoggedFirstHeartbeat = true;
                }
                else if (hasLoggedHeartbeatRecovery)
                {
                    _logger.LogInformation(
                        "Collector heartbeat recovered for {CollectorIdentifier} with status {Status}",
                        localState.CollectorIdentifier,
                        heartbeatResponse.Status);
                    hasLoggedHeartbeatRecovery = false;
                }

                consecutiveFailureCount = 0;
                await _collectorDelayStrategy.DelayAsync(
                    _collectorDelayStrategy.GetHeartbeatDelay(options.HeartbeatIntervalSeconds),
                    stoppingToken);
            }
            catch (HttpRequestException ex) when (ex.StatusCode is System.Net.HttpStatusCode.Unauthorized or System.Net.HttpStatusCode.NotFound)
            {
                consecutiveFailureCount++;
                hasLoggedHeartbeatRecovery = true;
                _logger.LogWarning(
                    "Collector heartbeat returned status code {StatusCode} for {CollectorIdentifier}, clearing token and re-registering",
                    ex.StatusCode,
                    localState.CollectorIdentifier);

                await _collectorIdentityStore.ClearCollectorTokenAsync(stoppingToken);
                localState.CollectorToken = null;
                localState.CollectorTokenIssuedUtc = null;

                try
                {
                    localState = await EnsureRegisteredAsync(localState, stoppingToken);
                    consecutiveFailureCount = 0;
                }
                catch (Exception regEx)
                {
                    _logger.LogError(regEx, "Collector re-registration failed after unauthorized heartbeat");
                    await _collectorDelayStrategy.DelayAsync(
                        _collectorDelayStrategy.GetRetryDelay(consecutiveFailureCount),
                        stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                consecutiveFailureCount++;
                hasLoggedHeartbeatRecovery = true;
                _logger.LogError(ex, "Collector heartbeat failed for {CollectorIdentifier}", localState.CollectorIdentifier);
                await _collectorDelayStrategy.DelayAsync(
                    _collectorDelayStrategy.GetRetryDelay(consecutiveFailureCount),
                    stoppingToken);
            }
        }

        _logger.LogInformation("Network Monitor collector stopping");
    }

    private async Task<CollectorLocalState> EnsureRegisteredAsync(CollectorLocalState localState, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrEmpty(localState.CollectorToken))
        {
            return localState;
        }

        var consecutiveFailureCount = 0;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var options = _optionsMonitor.CurrentValue;
                var registrationResponse = await _networkMonitorApiClient.RegisterCollectorAsync(
                    new CollectorRegistrationRequest
                    {
                        CollectorIdentifier = localState.CollectorIdentifier,
                        DisplayName = _machineInfoProvider.GetDisplayName(),
                        HostName = _machineInfoProvider.GetHostName(),
                        CollectorVersion = _machineInfoProvider.GetCollectorVersion(),
                        HeartbeatIntervalSeconds = Math.Max(1, options.HeartbeatIntervalSeconds)
                    },
                    cancellationToken);

                localState.CollectorToken = registrationResponse.CollectorToken;
                localState.CollectorTokenIssuedUtc = registrationResponse.CollectorTokenIssuedUtc;

                await _collectorIdentityStore.SaveStateAsync(localState, cancellationToken);

                _logger.LogInformation(
                    "Collector registration succeeded for {CollectorIdentifier} with token issued at {IssuedUtc}",
                    localState.CollectorIdentifier,
                    localState.CollectorTokenIssuedUtc);

                return localState;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                consecutiveFailureCount++;
                _logger.LogError(ex, "Collector registration failed for {CollectorIdentifier}", localState.CollectorIdentifier);
                await _collectorDelayStrategy.DelayAsync(
                    _collectorDelayStrategy.GetRetryDelay(consecutiveFailureCount),
                    cancellationToken);
            }
        }

        throw new OperationCanceledException("Collector registration was canceled");
    }
}
