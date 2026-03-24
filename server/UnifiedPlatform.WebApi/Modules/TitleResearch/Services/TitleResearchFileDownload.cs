namespace UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

public sealed class TitleResearchFileDownload
{
    public required Stream Content { get; init; }
    public required string FileName { get; init; }
    public required string ContentType { get; init; }
}
