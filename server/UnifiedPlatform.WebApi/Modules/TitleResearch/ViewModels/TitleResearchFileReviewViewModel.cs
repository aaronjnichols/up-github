namespace UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

public class TitleResearchFileReviewViewModel
{
    public int RequestId { get; set; }
    public int RequestSetId { get; set; }
    public TitleResearchRequestSetViewModel RequestSet { get; set; } = new();
    public TitleResearchRequestFileViewModel File { get; set; } = new();
    public TitleResearchExtractionResponse? OriginalExtraction { get; set; }
    public TitleResearchExtractionResponse? CorrectedExtraction { get; set; }
    public TitleResearchExtractionResponse EffectiveExtraction { get; set; } = new();
}
