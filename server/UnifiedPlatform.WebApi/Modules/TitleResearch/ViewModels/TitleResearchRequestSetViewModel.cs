namespace UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

public class TitleResearchRequestSetViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? OutputUrl { get; set; }
    public int CompletedFileCount { get; set; }
    public int FailedFileCount { get; set; }
    public long CreatedUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public long? ProcessingStartedUtc { get; set; }
    public long? ProcessingCompletedUtc { get; set; }
    public string ReviewStatus { get; set; } = string.Empty;
    public int ReviewedFileCount { get; set; }
    public int ReviewableFileCount { get; set; }
    public List<TitleResearchRequestFileViewModel> Files { get; set; } = [];
}
