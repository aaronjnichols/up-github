namespace UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

public class TitleResearchPromptViewModel
{
    public int? Id { get; set; }
    public string PromptType { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public long? CreatedUtc { get; set; }
    public string? CreatedBy { get; set; }
    public long? ModifiedUtc { get; set; }
    public string? ModifiedBy { get; set; }
}
