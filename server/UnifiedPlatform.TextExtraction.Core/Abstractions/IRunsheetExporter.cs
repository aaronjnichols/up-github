namespace UnifiedPlatform.TextExtraction.Core.Abstractions;

public interface IRunsheetExporter
{
    Task WriteCsvAsync(string outputPath, TitleResearchExtractionResponse response, CancellationToken cancellationToken = default);

    Task WriteXlsxAsync(string outputPath, TitleResearchExtractionResponse response, CancellationToken cancellationToken = default);

    Task<byte[]> CreateXlsxAsync(TitleResearchExtractionResponse response, CancellationToken cancellationToken = default);
}
