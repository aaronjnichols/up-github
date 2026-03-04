using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Abstractions;

public interface IAdapterRegistry
{
    IExtractionModelAdapter Resolve(string adapterName);
}
