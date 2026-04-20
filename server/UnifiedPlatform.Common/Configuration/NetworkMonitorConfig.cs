namespace UnifiedPlatform.Common.Configuration;

public class NetworkMonitorConfig
{
    public string CollectorBootstrapKey { get; init; } = string.Empty;
    public int DefaultHeartbeatIntervalSeconds { get; init; }
    public int DefaultOfflineThresholdSeconds { get; init; }
    public bool CollectorEndpointsEnabled { get; init; }
}
