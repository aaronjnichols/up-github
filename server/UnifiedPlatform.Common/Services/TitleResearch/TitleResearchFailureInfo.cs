namespace UnifiedPlatform.Common.Services.TitleResearch;

public static class TitleResearchFailureCodes
{
    public const string OversizedImage = "OVERSIZED_IMAGE";
    public const string TransientModelError = "TRANSIENT_MODEL_ERROR";
    public const string EmptyModelResponse = "EMPTY_MODEL_RESPONSE";
    public const string FileConversionError = "FILE_CONVERSION_ERROR";
    public const string ProcessingError = "PROCESSING_ERROR";
}

public sealed record TitleResearchFailureInfo(
    string Code,
    string Summary,
    int Attempts = 1,
    string? BatchRange = null,
    bool UsedCompaction = false);
