namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels
{
    public class Deployment
    {
        public int Id { get; set; }

        /// <summary>
        /// PDQ Package ID
        /// </summary>
        public string PackageId { get; set; } = null!;

        /// <summary>
        /// Human-readable package name
        /// </summary>
        public string PackageName { get; set; } = null!;

        /// <summary>
        /// Package version from PDQ
        /// </summary>
        public string PackageVersion { get; set; } = null!;

        /// <summary>
        /// Reference to computer in system
        /// </summary>
        public string ComputerId { get; set; } = null!;

        /// <summary>
        /// Computer name for display
        /// </summary>
        public string ComputerName { get; set; } = null!;

        /// <summary>
        /// Pending, Scheduled, Deployed, Failed, etc.
        /// </summary>
        public string DeploymentStatus { get; set; } = null!;

        /// <summary>
        /// NULL for immediate, datetime for scheduled
        /// </summary>
        public long? ScheduledDate { get; set; }

        /// <summary>
        /// When deployment was sent to PDQ
        /// </summary>
        public long? DeploymentDateUtc { get; set; }

        /// <summary>
        /// When deployment completed
        /// </summary>
        public long? CompletedDateUtc { get; set; }

        /// <summary>
        /// Error details if failed
        /// </summary>
        public string? ErrorMessage { get; set; }

        /// <summary>
        /// PDQ&apos;&apos;s deployment ID for tracking
        /// </summary>
        public string? PDQDeploymentId { get; set; }

        public long CreatedUtc { get; set; }

        public string CreatedBy { get; set; } = null!;

        public long ModifiedUtc { get; set; }

        public string ModifiedBy { get; set; } = null!;

        public bool IsDeleted { get; set; }
    }
}
