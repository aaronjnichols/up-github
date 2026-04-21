namespace UnifiedPlatform.ProjectLocator.Common.Contracts.V1;

public class CollectorRegistrationRequest
{
    public required string CollectorIdentifier { get; set; }
    public required string DisplayName { get; set; }
    public required string HostName { get; set; }
    public required int HeartbeatIntervalSeconds { get; set; }
    public required string CollectorVersion { get; set; }
}

public class CollectorRegistrationResponse
{
    public required string CollectorIdentifier { get; set; }
    public required long ServerUtc { get; set; }
    public required int HeartbeatIntervalSeconds { get; set; }
    public required int OfflineThresholdSeconds { get; set; }
    public required string CollectorToken { get; set; }
    public required long CollectorTokenIssuedUtc { get; set; }
}

public class CollectorHeartbeatRequest
{
    public required string CollectorIdentifier { get; set; }
    public required Guid HeartbeatId { get; set; }
    public required string DisplayName { get; set; }
    public required string HostName { get; set; }
    public required string CollectorVersion { get; set; }
    public required int HeartbeatIntervalSeconds { get; set; }
    public required long CollectorHeartbeatUtc { get; set; }
}

public class CollectorHeartbeatResponse
{
    public required string CollectorIdentifier { get; set; }
    public required long ServerUtc { get; set; }
    public required string Status { get; set; }
    public required long? LastHeartbeatUtc { get; set; }
    public required int HeartbeatIntervalSeconds { get; set; }
    public required int OfflineThresholdSeconds { get; set; }
}

public static class NetworkMonitorHeaderNames
{
    public const string CollectorToken = "X-Collector-Token";
    public const string BootstrapKey = "X-Bootstrap-Key";
}
