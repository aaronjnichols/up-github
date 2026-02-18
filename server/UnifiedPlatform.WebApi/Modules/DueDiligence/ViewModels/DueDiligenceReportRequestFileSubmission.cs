namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceReportRequestFileSubmission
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
    }
}
