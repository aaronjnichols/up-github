using System.Text.Json;

namespace Collector.Installer;

public class ConfigActions
{
    private const string ProgramDataRelativePath = @"Atwell\UnifiedPlatform\NetworkMonitorCollector";
    private const string ConfigFileName = "appsettings.installed.json";
    private const string StateFileName = "collector-state.json";

    [CustomAction]
    public static ActionResult WriteConfigFile(Session session)
    {
        session.Log("Begin WriteConfigFile custom action");

        try
        {
            var programDataPath = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            var configDirectory = Path.Combine(programDataPath, ProgramDataRelativePath);
            var configFilePath = Path.Combine(configDirectory, ConfigFileName);
            var stateFilePath = Path.Combine(configDirectory, StateFileName);

            Directory.CreateDirectory(configDirectory);

            var existingConfig = ReadExistingConfig(configFilePath);
            var newConfig = CreateMergedConfig(session, existingConfig);

            var newWebApiBaseUrl = newConfig.NetworkMonitorCollector?.WebApiBaseUrl;
            var oldWebApiBaseUrl = existingConfig.NetworkMonitorCollector?.WebApiBaseUrl;

            var urlChanged = false;
            if (newWebApiBaseUrl is { Length: > 0 } newUrl && oldWebApiBaseUrl is { Length: > 0 } oldUrl)
            {
                urlChanged = !NormalizeUrl(newUrl).Equals(NormalizeUrl(oldUrl), StringComparison.OrdinalIgnoreCase);
            }

            if (urlChanged && File.Exists(stateFilePath))
            {
                session.Log($"WebApiBaseUrl changed from '{oldWebApiBaseUrl}' to '{newWebApiBaseUrl}'. Deleting state file.");
                File.Delete(stateFilePath);
            }

            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(newConfig, jsonOptions);
            File.WriteAllText(configFilePath, json);

            session.Log($"Config file written to: {configFilePath}");

            using var key = Microsoft.Win32.Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Atwell\UnifiedPlatform\NetworkMonitorCollector");
            key?.SetValue("Configured", "1");
        }
        catch (Exception ex)
        {
            session.Log($"Error in WriteConfigFile: {ex}");
            return ActionResult.Failure;
        }

        return ActionResult.Success;
    }

    private static InstalledConfig ReadExistingConfig(string configFilePath)
    {
        if (!File.Exists(configFilePath))
        {
            return new InstalledConfig();
        }

        try
        {
            var json = File.ReadAllText(configFilePath);
            return JsonSerializer.Deserialize<InstalledConfig>(json) ?? new InstalledConfig();
        }
        catch
        {
            return new InstalledConfig();
        }
    }

    private static InstalledConfig CreateMergedConfig(Session session, InstalledConfig existing)
    {
        var webApiBaseUrl = NormalizeString(GetPropertyValue(session, "WEBAPIBASEURL"));
        var bootstrapKey = NormalizeString(GetPropertyValue(session, "BOOTSTRAPKEY"));
        var displayName = NormalizeString(GetPropertyValue(session, "DISPLAYNAME"));

        var result = new InstalledConfig
        {
            NetworkMonitorCollector = new NetworkMonitorCollectorConfig()
        };

        result.NetworkMonitorCollector.WebApiBaseUrl = !string.IsNullOrEmpty(webApiBaseUrl)
            ? webApiBaseUrl
            : existing.NetworkMonitorCollector?.WebApiBaseUrl ?? string.Empty;

        result.NetworkMonitorCollector.BootstrapKey = !string.IsNullOrEmpty(bootstrapKey)
            ? bootstrapKey
            : existing.NetworkMonitorCollector?.BootstrapKey ?? string.Empty;

        result.NetworkMonitorCollector.DisplayName = !string.IsNullOrEmpty(displayName)
            ? displayName
            : existing.NetworkMonitorCollector?.DisplayName ?? string.Empty;

        return result;
    }

    private static string? NormalizeString(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value!.Trim();
    }

    private static string NormalizeUrl(string url)
    {
        return url.Trim().TrimEnd('/');
    }

    private static string? GetPropertyValue(Session session, string propertyName)
    {
        if (session.CustomActionData.ContainsKey(propertyName))
        {
            return session.CustomActionData[propertyName];
        }

        return session[propertyName];
    }
}

public class InstalledConfig
{
    public NetworkMonitorCollectorConfig? NetworkMonitorCollector { get; set; }
}

public class NetworkMonitorCollectorConfig
{
    public string? WebApiBaseUrl { get; set; }
    public string? BootstrapKey { get; set; }
    public string? DisplayName { get; set; }
}
