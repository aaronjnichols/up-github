namespace UnifiedPlatform.DocumentProcessor.Service.Models
{
    internal record ProcessingOptions
    {
        public string ChunkingStrategy { get; init; } = "hierarchical";
        public int MaxChunkTokens { get; init; } = 400;
        public bool PreserveStructure { get; init; } = true;
        public string PdfTableHandling { get; init; } = "standard";
        public bool OcrEnabled { get; init; } = false;
        public string ExportFormat { get; init; } = "markdown";
    }
}
