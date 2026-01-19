namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceReportRequestViewModel
    {
        public int Id { get; set; }
        public required string FileName { get; set; }
        public required string FileType { get; set; }
        public long FileSize { get; set; }
        public required string FileUrl { get; set; }
        public required string ProjectName { get; set; }
        public required string ProjectNumber { get; set; }
        public required string CompanyName { get; set; }
        public required string DrawnBy { get; set; }
        public required string LogoUrl { get; set; }
        public int MapScale { get; set; }
        public bool IncludeReport { get; set; }
        public long CreatedUtc { get; set; }
        public required string CreatedBy { get; set; }
        public long ModifiedUtc { get; set; }
        public required string ModifiedBy { get; set; }
    }
}
