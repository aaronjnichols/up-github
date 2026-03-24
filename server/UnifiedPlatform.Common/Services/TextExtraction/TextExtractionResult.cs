namespace UnifiedPlatform.Common.Services.TextExtraction
{
    public sealed record TextExtractionResult<T>(T Parsed, string RawResponseText);
}
