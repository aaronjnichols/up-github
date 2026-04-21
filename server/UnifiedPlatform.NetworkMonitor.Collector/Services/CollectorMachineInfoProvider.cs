using System.Reflection;
using Microsoft.Extensions.Options;
using UnifiedPlatform.NetworkMonitor.Collector.Configuration;

namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public class CollectorMachineInfoProvider : ICollectorMachineInfoProvider
{
    private readonly IOptions<NetworkMonitorCollectorOptions> _options;

    public CollectorMachineInfoProvider(IOptions<NetworkMonitorCollectorOptions> options)
    {
        _options = options;
    }

    public string GetHostName()
    {
        return Environment.MachineName;
    }

    public string GetDisplayName()
    {
        return string.IsNullOrWhiteSpace(_options.Value.DisplayName)
            ? Environment.MachineName
            : _options.Value.DisplayName.Trim();
    }

    public string GetCollectorVersion()
    {
        return Assembly.GetEntryAssembly()?.GetName().Version?.ToString(3)
            ?? Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)
            ?? "1.0.0";
    }
}
