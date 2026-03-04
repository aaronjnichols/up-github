using UnifiedPlatform.TextExtraction.Core.Abstractions;
namespace UnifiedPlatform.TextExtraction.Core.Services;

public sealed class AdapterRegistry(IEnumerable<IExtractionModelAdapter> adapters) : IAdapterRegistry
{
    private readonly Dictionary<string, IExtractionModelAdapter> _adapters = BuildMap(adapters);

    public IExtractionModelAdapter Resolve(string adapterName)
    {
        var key = adapterName.Trim().ToLowerInvariant();
        if (_adapters.TryGetValue(key, out var adapter))
        {
            return adapter;
        }

        var supported = string.Join(", ", _adapters.Keys.OrderBy(x => x, StringComparer.OrdinalIgnoreCase));
        throw new InvalidOperationException($"Unsupported adapter '{adapterName}'. Supported adapters: {supported}");
    }
    private static Dictionary<string, IExtractionModelAdapter> BuildMap(IEnumerable<IExtractionModelAdapter> adapters)
    {
        var map = new Dictionary<string, IExtractionModelAdapter>(StringComparer.OrdinalIgnoreCase);
        foreach (var adapter in adapters)
        {
            foreach (var alias in adapter.Aliases)
            {
                var key = alias.Trim().ToLowerInvariant();
                if (!map.TryAdd(key, adapter))
                {
                    throw new InvalidOperationException($"Duplicate adapter alias registered: {alias}");
                }
            }
        }

        return map;
    }
}
