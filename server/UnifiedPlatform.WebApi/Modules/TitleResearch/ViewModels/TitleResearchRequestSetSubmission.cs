namespace UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

public class TitleResearchRequestSetSubmission
{
    public string CorrelationKey { get; set; } = string.Empty;
    public List<TitleResearchRequestFileSubmission> Files { get; set; } = [];
}
