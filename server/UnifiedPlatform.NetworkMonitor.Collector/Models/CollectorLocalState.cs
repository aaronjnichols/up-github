namespace UnifiedPlatform.NetworkMonitor.Collector.Models;

public class CollectorLocalState
{
    public string CollectorIdentifier { get; set; } = string.Empty;
    public string? CollectorToken { get; set; }
    public long? CollectorTokenIssuedUtc { get; set; }
}
