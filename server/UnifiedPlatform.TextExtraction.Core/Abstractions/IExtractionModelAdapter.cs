using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Abstractions;

public interface IExtractionModelAdapter
{
    IReadOnlyCollection<string> Aliases { get; }

    Task<AdapterResult> ExecuteAsync(AdapterRequest request, CancellationToken cancellationToken = default);
}
