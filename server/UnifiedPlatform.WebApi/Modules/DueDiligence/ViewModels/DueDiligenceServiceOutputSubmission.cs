namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceServiceOutputSubmission
    {
        /// <summary>
        /// A short, unique code identifying the output.
        /// </summary>
        public required string Code { get; set; }

        /// <summary>
        /// Display name for the output.
        /// </summary>
        public required string Name { get; set; }

        /// <summary>
        /// Whether the output is active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The options available for this output.
        /// </summary>
        public List<DueDiligenceServiceOutputOptionSubmission> Options { get; set; } = [];
    }
}
