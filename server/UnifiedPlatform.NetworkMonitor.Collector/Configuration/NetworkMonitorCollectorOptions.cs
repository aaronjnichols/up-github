namespace UnifiedPlatform.NetworkMonitor.Collector.Configuration;

public class NetworkMonitorCollectorOptions
{
    public const string SectionName = "NetworkMonitorCollector";
    public string WebApiBaseUrl { get; set; } = "https://localhost:7188";
    public string BootstrapKey { get; set; } = string.Empty;
    public int HeartbeatIntervalSeconds { get; set; } = 60;
    public int RequestTimeoutSeconds { get; set; } = 30;
    public string DisplayName { get; set; } = string.Empty;
    public string StateDirectory { get; set; } = @"%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector";
    public string InstalledSettingsFilePath { get; set; } = @"%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\appsettings.installed.json";
    public string LogDirectory { get; set; } = @"%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\logs";
    public string StartupErrorFilePath { get; set; } = @"%ProgramData%\Atwell\UnifiedPlatform\NetworkMonitorCollector\startup-error.txt";
}
