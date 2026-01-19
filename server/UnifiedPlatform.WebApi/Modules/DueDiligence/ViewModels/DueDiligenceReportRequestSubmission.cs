namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceReportRequestSubmission
    {
        /// <summary>
        /// Original uploaded file name.
        /// </summary>
        public required string FileName { get; set; }

        /// <summary>
        /// File type (e.g. extension or MIME-like code).
        /// </summary>
        public required string FileType { get; set; }

        /// <summary>
        /// File size in bytes.
        /// </summary>
        public long FileSize { get; set; }

        /// <summary>
        /// URL to the uploaded file.
        /// </summary>
        public required string FileUrl { get; set; }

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
    }
}
