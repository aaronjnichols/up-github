namespace UnifiedPlatform.WebApi.Modules.ProjectLocator.Security
{
    public class ProjectLocatorAuthorizationPolicies
    {
        public const string ProjectLocatorUser = "ProjectLocatorUser";
        public const string ProjectLocatorAdminOnly = "ProjectLocatorAdminOnly";
        public const string ProjectLocatorAdminOrApiKey = "ProjectLocatorAdminOrApiKey";
        public const string ProjectLocatorApiKey = "ProjectLocatorApiKey";
    }
}
