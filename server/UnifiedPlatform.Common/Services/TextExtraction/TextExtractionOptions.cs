namespace UnifiedPlatform.Common.Services.TextExtraction
{
    public class TextExtractionOptions
    {
        public string OutputJsonSchema { get; set; } = string.Empty;
        public required string SystemPrompt { get; set; }
        public string? UserPrompt { get; set; }
        public byte[]? Image { get; set; }
        public IReadOnlyList<TextExtractionImage> Images { get; set; } = [];
        public required string Url { get; set; }
        public required string ModelId { get; set; }
        public required string ApiKey { get; set; }
        public int RequestTimeoutSeconds { get; set; } = 300;

        public IReadOnlyList<TextExtractionImage> GetImages()
        {
            if (Images.Count > 0)
            {
                return Images;
            }

            if (Image is { Length: > 0 })
            {
                return [new TextExtractionImage { Data = Image }];
            }

            return [];
        }
    }
}
