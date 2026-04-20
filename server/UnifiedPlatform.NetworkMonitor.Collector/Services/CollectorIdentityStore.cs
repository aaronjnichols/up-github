using System.Text.Json;
using Microsoft.Extensions.Options;
using UnifiedPlatform.NetworkMonitor.Collector.Configuration;
using UnifiedPlatform.NetworkMonitor.Collector.Models;

namespace UnifiedPlatform.NetworkMonitor.Collector.Services;

public class CollectorIdentityStore : ICollectorIdentityStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IOptions<NetworkMonitorCollectorOptions> _options;
    private readonly ILogger<CollectorIdentityStore> _logger;

    public CollectorIdentityStore(
        IOptions<NetworkMonitorCollectorOptions> options,
        ILogger<CollectorIdentityStore> logger)
    {
        _options = options;
        _logger = logger;
    }

    public CollectorStateOptions GetStateOptions()
    {
        var stateDirectory = Environment.ExpandEnvironmentVariables(_options.Value.StateDirectory);
        var normalizedDirectory = Path.GetFullPath(stateDirectory);
        var stateFilePath = Path.Combine(normalizedDirectory, "collector-state.json");

        return new CollectorStateOptions
        {
            StateDirectory = normalizedDirectory,
            StateFilePath = stateFilePath
        };
    }

    public async Task<string> GetOrCreateCollectorIdentifierAsync(CancellationToken cancellationToken = default)
    {
        var state = await GetOrCreateStateAsync(cancellationToken);
        return state.CollectorIdentifier;
    }

    public async Task<CollectorLocalState> GetOrCreateStateAsync(CancellationToken cancellationToken = default)
    {
        var stateOptions = GetStateOptions();
        Directory.CreateDirectory(stateOptions.StateDirectory);

        if (File.Exists(stateOptions.StateFilePath))
        {
            try
            {
                var json = await File.ReadAllTextAsync(stateOptions.StateFilePath, cancellationToken);
                var existingState = JsonSerializer.Deserialize<CollectorLocalState>(json, JsonOptions);

                if (existingState is not null && Guid.TryParse(existingState.CollectorIdentifier, out _))
                {
                    _logger.LogInformation("Loaded collector state from {StateFilePath}", stateOptions.StateFilePath);
                    return existingState;
                }

                _logger.LogWarning("Invalid collector state file at {StateFilePath}, creating new state", stateOptions.StateFilePath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to read collector state file at {StateFilePath}, creating new state", stateOptions.StateFilePath);
            }
        }

        var collectorIdentifier = Guid.NewGuid().ToString("D");
        var newState = new CollectorLocalState
        {
            CollectorIdentifier = collectorIdentifier
        };

        await SaveStateAsync(newState, cancellationToken);
        _logger.LogInformation("Created new collector state at {StateFilePath}", stateOptions.StateFilePath);
        return newState;
    }

    public async Task SaveStateAsync(CollectorLocalState state, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(state);

        var stateOptions = GetStateOptions();
        Directory.CreateDirectory(stateOptions.StateDirectory);

        var json = JsonSerializer.Serialize(state, JsonOptions);
        await File.WriteAllTextAsync(stateOptions.StateFilePath, json, cancellationToken);

        _logger.LogDebug("Saved collector state to {StateFilePath}", stateOptions.StateFilePath);
    }

    public async Task ClearCollectorTokenAsync(CancellationToken cancellationToken = default)
    {
        var stateOptions = GetStateOptions();

        if (!File.Exists(stateOptions.StateFilePath))
        {
            _logger.LogDebug("No collector state file exists to clear token from");
            return;
        }

        try
        {
            var json = await File.ReadAllTextAsync(stateOptions.StateFilePath, cancellationToken);
            var existingState = JsonSerializer.Deserialize<CollectorLocalState>(json, JsonOptions);

            if (existingState is null)
            {
                _logger.LogWarning("Could not deserialize existing state when clearing token");
                return;
            }

            if (existingState.CollectorToken is null && existingState.CollectorTokenIssuedUtc is null)
            {
                _logger.LogDebug("No token present in collector state, nothing to clear");
                return;
            }

            existingState.CollectorToken = null;
            existingState.CollectorTokenIssuedUtc = null;

            await SaveStateAsync(existingState, cancellationToken);
            _logger.LogInformation("Cleared collector token from state file");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to clear collector token from state file");
            throw;
        }
    }
}
