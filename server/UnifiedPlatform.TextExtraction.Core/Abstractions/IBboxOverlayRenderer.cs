namespace UnifiedPlatform.TextExtraction.Core.Abstractions;

public interface IBboxOverlayRenderer
{
    Task<IReadOnlyList<string>> RenderAsync(
        TitleResearchExtractionResponse payload,
        IReadOnlyList<string> imagePaths,
        string outputDirectory,
        CancellationToken cancellationToken = default);
}
