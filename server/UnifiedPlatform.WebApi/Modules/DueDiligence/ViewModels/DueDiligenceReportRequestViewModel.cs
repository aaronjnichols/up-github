namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceReportRequestViewModel
    {
        public int Id { get; set; }
        public List<DueDiligenceReportRequestFileViewModel> Files { get; set; } = [];
        public required string ProjectName { get; set; }
        public required string ProjectNumber { get; set; }
        public required string CompanyName { get; set; }
        public required string DrawnBy { get; set; }
        public required string LogoUrl { get; set; }
        public int MapScale { get; set; }
        public bool IncludeReport { get; set; }
        public int? PromptProfileId { get; set; }
        public string? PromptProfileCode { get; set; }
        public string? PromptProfileName { get; set; }
        public long CreatedUtc { get; set; }
        public required string CreatedBy { get; set; }
        public long ModifiedUtc { get; set; }
        public required string ModifiedBy { get; set; }
        public long? ProcessingStartedUtc { get; set; }

        public long? ProcessingCompletedUtc { get; set; }
        public required string Status { get; set; }
    }
}
