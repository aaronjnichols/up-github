namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceReportRequestOutputViewModel
    {
        public int Id { get; set; }
        public int ReportRequestId { get; set; }
        public required string FileName { get; set; }
        public required string FileType { get; set; }
        public long FileSize { get; set; }
        public required string FileUrl { get; set; }
        public long CreatedUtc { get; set; }
        public required string CreatedBy { get; set; }
        public long ModifiedUtc { get; set; }
        public required string ModifiedBy { get; set; }
    }
}
