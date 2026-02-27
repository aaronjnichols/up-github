namespace UnifiedPlatform.Common.Services.TextExtraction
{
    public class TextExtractionOptions
    {
        public string OutputJsonSchema { get; set; } = string.Empty;
        public required string SystemPrompt { get; set; }
        public required byte[] Image { get; set; }
        public required string Url { get; set; }
        public required string ModelId { get; set; }
        public required string ApiKey { get; set; }
    }
}
