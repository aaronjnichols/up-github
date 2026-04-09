namespace UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

public class TitleResearchRequestFileViewModel
{
    public int Id { get; set; }
    public int RequestSetId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string Status { get; set; } = string.Empty;
    public long CreatedUtc { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public long ModifiedUtc { get; set; }
    public string ModifiedBy { get; set; } = string.Empty;
    public long? ProcessingStartedUtc { get; set; }
    public long? ProcessingCompletedUtc { get; set; }
    public string DownloadUrl { get; set; } = string.Empty;
    public string ReviewStatus { get; set; } = string.Empty;
    public long? ReviewedUtc { get; set; }
    public string? ReviewedBy { get; set; }
    public string? Log { get; set; }
    public string? FailureCode { get; set; }
    public string? FailureSummary { get; set; }
    public bool HasCorrections { get; set; }
    public bool CanReview { get; set; }
}
