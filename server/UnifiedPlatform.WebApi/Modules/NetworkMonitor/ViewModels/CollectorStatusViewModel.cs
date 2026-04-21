namespace UnifiedPlatform.WebApi.Modules.NetworkMonitor.ViewModels;

public class CollectorStatusViewModel
{
    public required string CollectorIdentifier { get; set; }
    public required string DisplayName { get; set; }
    public required string HostName { get; set; }
    public required string Status { get; set; }
    public long? LastRegistrationUtc { get; set; }
    public string? LastRegistrationAddress { get; set; }
    public string? LastRegistrationVersion { get; set; }
    public long? LastHeartbeatUtc { get; set; }
    public string? LastHeartbeatAddress { get; set; }
    public string? LastHeartbeatVersion { get; set; }
    public int HeartbeatIntervalSeconds { get; set; }
    public int OfflineThresholdSeconds { get; set; }
}
