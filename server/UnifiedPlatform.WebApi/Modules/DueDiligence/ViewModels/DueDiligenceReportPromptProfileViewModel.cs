namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

public class DueDiligenceReportPromptProfileViewModel
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool HasRequiredPrompts { get; set; }
    public long CreatedUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public List<DueDiligencePromptViewModel> Prompts { get; set; } = [];
}
