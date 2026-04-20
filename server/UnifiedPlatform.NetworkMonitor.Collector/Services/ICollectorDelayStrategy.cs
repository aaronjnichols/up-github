namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public interface ICollectorDelayStrategy
{
    TimeSpan GetHeartbeatDelay(int heartbeatIntervalSeconds);
    TimeSpan GetRetryDelay(int consecutiveFailureCount);
    Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken);
}
