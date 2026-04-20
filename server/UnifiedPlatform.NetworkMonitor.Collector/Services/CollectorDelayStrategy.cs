namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public class CollectorDelayStrategy : ICollectorDelayStrategy
{
    public TimeSpan GetHeartbeatDelay(int heartbeatIntervalSeconds)
    {
        return TimeSpan.FromSeconds(Math.Max(1, heartbeatIntervalSeconds));
    }

    public TimeSpan GetRetryDelay(int consecutiveFailureCount)
    {
        return consecutiveFailureCount switch
        {
            <= 1 => TimeSpan.FromSeconds(5),
            2 => TimeSpan.FromSeconds(15),
            3 => TimeSpan.FromSeconds(30),
            _ => TimeSpan.FromSeconds(60)
        };
    }

    public Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        return Task.Delay(delay, cancellationToken);
    }
}
