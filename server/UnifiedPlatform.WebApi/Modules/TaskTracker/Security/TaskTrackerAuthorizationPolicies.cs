namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Security
{
    public class TaskTrackerAuthorizationPolicies
    {
        public const string TaskTrackerUserVerification = "TaskTrackerUserVerification";
        public const string TaskTrackerAdminVerification = "TaskTrackerAdminVerification";
        public const string TaskTrackerInternalApiKeyVerification = "TaskTrackerInternalApiKeyVerification";
    }
}
