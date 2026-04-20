namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public interface ICollectorMachineInfoProvider
{
    string GetHostName();
    string GetDisplayName();
    string GetCollectorVersion();
}
