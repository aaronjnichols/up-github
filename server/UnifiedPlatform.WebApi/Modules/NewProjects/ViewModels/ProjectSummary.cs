namespace UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels
{
    /// <summary>
    /// Represents a summary of a project.
    /// </summary>
    public class ProjectSummary
    {
        /// <summary>
        /// The profit center associated with the project.
        /// </summary>
        public required string ProfitCenter { get; set; }

        /// <summary>
        /// The project manager.
        /// </summary>
        public required string ProjectManager { get; set; }

        /// <summary>
        /// The contact person for the project.
        /// </summary>
        public required string Contact { get; set; }

        /// <summary>
        /// The client for the project.
        /// </summary>
        public required string Client { get; set; }

        /// <summary>
        /// The project identifier.
        /// </summary>
        public required string Project { get; set; }

        /// <summary>
        /// The name of the project.
        /// </summary>
        public required string ProjectName { get; set; }

        /// <summary>
        /// The location of the project.
        /// </summary>
        public required string Location { get; set; }

        /// <summary>
        /// The contract identifier.
        /// </summary>
        public required decimal Contract { get; set; }

        /// <summary>
        /// The project description.
        /// </summary>
        public required string Description { get; set; }

        /// <summary>
        /// The stage date of the project.
        /// </summary>
        public required DateOnly StageDate { get; set; }

        /// <summary>
        /// Either 'P' for Proposals or 'R' for Projects
        /// </summary>
        public required string ChargeType { get; set; }

        /// <summary>
        /// The name of the Senior Vice President overseeing the project.
        /// </summary>
        public required string SeniorVP { get; set; }

        /// <summary>
        /// The name of the Principal / Regional Vice President overseeing the project.
        /// </summary>
        public required string RegionalVP { get; set; }

        /// <summary>
        /// The name of the VP/Sr Director overseeing the project.
        /// </summary>
        public required string SeniorDirector { get; set; }

        /// <summary>
        /// The name of the Project Manager overseeing the project.
        /// </summary>
        public required string Director { get; set; }
    }

    public class ProjectSummaryWithProfitCenter : ProjectSummary
    {
        public required string Level1 { get; set; }
        public required string Level1Label { get; set; }
        public required string Level1Code { get; set; }
        public required string Level2 { get; set; }
        public required string Level2Label { get; set; }
        public required string Level2Code { get; set; }
        public required string Level3 { get; set; }
        public required string Level3Label { get; set; }
        public required string Level3Code { get; set; }
        public required string Level4 { get; set; }
        public required string Level4Label { get; set; }
        public required string Level4Code { get; set; }
        public required string Level5 { get; set; }
        public required string Level5Label { get; set; }
        public required string Level5Code { get; set; }
    }
}
