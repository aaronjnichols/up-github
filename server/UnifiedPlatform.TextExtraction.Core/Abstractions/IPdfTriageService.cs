using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Abstractions;

public interface IPdfTriageService
{
    Task<PdfTriageResult> RunAsync(PdfTriageOptions options, CancellationToken cancellationToken = default);
}
