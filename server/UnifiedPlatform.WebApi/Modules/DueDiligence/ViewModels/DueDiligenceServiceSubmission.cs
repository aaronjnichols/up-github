namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceServiceSubmission
    {
        /// <summary>
        /// A short, unique code identifying the due diligence service.
        /// </summary>
        public required string Code { get; set; }

        /// <summary>
        /// Display name for the due diligence service.
        /// </summary>
        public required string Name { get; set; }

        /// <summary>
        /// Description of what this due diligence service represents.
        /// </summary>
        public required string Description { get; set; }

        /// <summary>
        /// Whether the service is active.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
