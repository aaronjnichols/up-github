namespace UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels
{
    /// <summary>
    /// The organization code representation.
    /// </summary>
    public class OrgCode
    {
        /// <summary>
        /// The organization code.
        /// </summary>
        public required string Code { get; set; }

        /// <summary>
        /// The level of the organization code.
        /// </summary>
        public required int OrgLevel { get; set; }

        /// <summary>
        /// The display name for the organization level.
        /// </summary>
        public required string OrgLevelLabel { get; set; }

        /// <summary>
        /// The display name for the organization code.
        /// </summary>
        public required string Label { get; set; }

        /// <summary>
        /// 'A' for Active, 'I' for Inactive
        /// </summary>
        public required string Status { get; set; }
    }
}
