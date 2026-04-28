namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

public class DueDiligencePromptViewModel
{
    public int? Id { get; set; }
    public int PromptProfileId { get; set; }
    public string PromptProfileCode { get; set; } = string.Empty;
    public string PromptType { get; set; } = string.Empty;
    public string Prompt { get; set; } = string.Empty;
    public long? CreatedUtc { get; set; }
    public string? CreatedBy { get; set; }
    public long? ModifiedUtc { get; set; }
    public string? ModifiedBy { get; set; }
}
