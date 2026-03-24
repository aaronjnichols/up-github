namespace UnifiedPlatform.Common.Services.TextExtraction
{
    public class TextExtractionImage
    {
        public required byte[] Data { get; set; }
        public string MediaType { get; set; } = "image/png";
    }
}
