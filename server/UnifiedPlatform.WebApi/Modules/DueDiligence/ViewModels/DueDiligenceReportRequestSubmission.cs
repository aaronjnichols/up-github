namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceReportRequestSubmission
    {
        /// <summary>
        /// List of uploaded files.
        /// </summary>
        public List<DueDiligenceReportRequestFileSubmission> Files { get; set; } = [];

        /// <summary>
        /// Project name.
        /// </summary>
        public required string ProjectName { get; set; }

        /// <summary>
        /// Project number.
        /// </summary>
        public required string ProjectNumber { get; set; }

        /// <summary>
        /// Company name.
        /// </summary>
        public required string CompanyName { get; set; }

        /// <summary>
        /// Name/initials for who drew the exhibit.
        /// </summary>
        public required string DrawnBy { get; set; }

        /// <summary>
        /// URL to a logo image.
        /// </summary>
        public required string LogoUrl { get; set; }

        /// <summary>
        /// Scale value for the map.
        /// </summary>
        public int MapScale { get; set; }

        /// <summary>
        /// Whether to include the report.
        /// </summary>
        public bool IncludeReport { get; set; } = true;

        /// <summary>
        /// The report prompt profile to use when report generation is enabled.
        /// </summary>
        public int? PromptProfileId { get; set; }

        /// <summary>
        /// List of selected services and their configuration.
        /// </summary>
        public List<ReportRequestServiceSubmission> Services { get; set; } = [];
    }
}
