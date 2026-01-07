namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels
{
    public class DeployRequest
    {
        /// <summary>
        /// The PDQ ID of the package to deploy
        /// </summary>
        public required string PackageId { get; set; }

        /// <summary>
        /// The PDQ ID of the target computer
        /// </summary>
        public required string TargetId { get; set; }
    }
}
