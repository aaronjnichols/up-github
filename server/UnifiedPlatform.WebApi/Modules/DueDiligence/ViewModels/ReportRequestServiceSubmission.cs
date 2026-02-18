namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class ReportRequestServiceSubmission
    {
        public int ServiceId { get; set; }
        public Dictionary<string, object>? Options { get; set; }
        public List<ReportRequestOutputSubmission>? SelectedOutputs { get; set; }
    }

    public class ReportRequestOutputSubmission
    {
        public string Code { get; set; } = null!;
        public Dictionary<string, object>? Options { get; set; }
    }
}
