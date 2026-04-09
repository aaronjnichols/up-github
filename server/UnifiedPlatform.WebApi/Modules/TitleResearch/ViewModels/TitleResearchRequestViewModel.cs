namespace UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

public class TitleResearchRequestViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? RunbookUrl { get; set; }
    public int CompletedFileCount { get; set; }
    public int FailedFileCount { get; set; }
    public long CreatedUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public long? ProcessingStartedUtc { get; set; }
    public long? ProcessingCompletedUtc { get; set; }
    public List<TitleResearchRequestSetViewModel> RequestSets { get; set; } = [];
}
