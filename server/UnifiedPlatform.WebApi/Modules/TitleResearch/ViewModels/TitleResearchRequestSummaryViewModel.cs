namespace UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

public class TitleResearchRequestSummaryViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public int RequestSetCount { get; set; }
    public int FileCount { get; set; }
    public int CompletedFileCount { get; set; }
    public int FailedFileCount { get; set; }
    public long CreatedUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public long? ProcessingStartedUtc { get; set; }
    public long? ProcessingCompletedUtc { get; set; }
}
