namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

public class DueDiligenceReportPromptProfileSummaryViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasRequiredPrompts { get; set; }
}
