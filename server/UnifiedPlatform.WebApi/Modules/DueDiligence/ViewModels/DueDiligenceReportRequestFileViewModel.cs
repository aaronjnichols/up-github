namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceReportRequestFileViewModel
    {
        public int Id { get; set; }
        public required string FileName { get; set; }
        public required string FileType { get; set; }
        public long FileSize { get; set; }
        public required string FileUrl { get; set; }
    }
}
