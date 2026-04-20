using UnifiedPlatform.NetworkMonitor.Collector.Configuration;
using UnifiedPlatform.NetworkMonitor.Collector.Models;

namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public interface ICollectorIdentityStore
{
    Task<string> GetOrCreateCollectorIdentifierAsync(CancellationToken cancellationToken = default);
    Task<CollectorLocalState> GetOrCreateStateAsync(CancellationToken cancellationToken = default);
    Task SaveStateAsync(CollectorLocalState state, CancellationToken cancellationToken = default);
    Task ClearCollectorTokenAsync(CancellationToken cancellationToken = default);
    CollectorStateOptions GetStateOptions();
}
