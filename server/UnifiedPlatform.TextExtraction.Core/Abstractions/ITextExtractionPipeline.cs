using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Abstractions;

public interface ITextExtractionPipeline
{
    Task<TextExtractionPipelineResult> RunAsync(TextExtractionRunOptions options, CancellationToken cancellationToken = default);
}
