namespace UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels
{
    public class DueDiligenceServiceOptionSubmission
    {
        /// <summary>
        /// Code describing the type of the option value.
        /// </summary>
        public required string TypeCode { get; set; }

        /// <summary>
        /// A short, unique code identifying the option.
        /// </summary>
        public required string Code { get; set; }

        /// <summary>
        /// Display name for the option.
        /// </summary>
        public required string Name { get; set; }

        /// <summary>
        /// Default value for the option.
        /// </summary>
        public required string DefaultValue { get; set; }

        /// <summary>
        /// Metadata for the option.
        /// </summary>
        public string? Metadata { get; set; }

        /// <summary>
        /// Whether the option is active.
        /// </summary>
        public bool IsActive { get; set; } = true;
    }
}
