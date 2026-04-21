using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;

namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public interface INetworkMonitorApiClient
{
    Task<CollectorRegistrationResponse> RegisterCollectorAsync(
        CollectorRegistrationRequest request,
        CancellationToken cancellationToken = default);
    Task<CollectorHeartbeatResponse> SendHeartbeatAsync(
        CollectorHeartbeatRequest request,
        string collectorToken,
        CancellationToken cancellationToken = default);
}
