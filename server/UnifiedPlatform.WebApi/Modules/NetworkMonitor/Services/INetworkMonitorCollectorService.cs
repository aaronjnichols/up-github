using UnifiedPlatform.ProjectLocator.Common.Contracts.V1;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;

public interface INetworkMonitorCollectorService
{
    Task<IReadOnlyList<CollectorStatusViewModel>> GetCollectorsAsync(CancellationToken cancellationToken = default);
    Task<CollectorStatusViewModel?> GetCollectorAsync(string collectorIdentifier, CancellationToken cancellationToken = default);
    Task<CollectorRegistrationResponse> RegisterCollectorAgentAsync(
        CollectorRegistrationRequest request,
        string? remoteAddress,
        CancellationToken cancellationToken = default);
    Task<CollectorHeartbeatResponse?> RecordHeartbeatAsync(
        CollectorHeartbeatRequest request,
        string? collectorToken,
        string? remoteAddress,
        CancellationToken cancellationToken = default);
}
