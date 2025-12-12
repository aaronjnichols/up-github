using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.ProjectFolderCreator.Worker.Services
{
    public class WorkerUserService : ICurrentUserService
    {
        public string UnknownUserName => "WorkerService";

        public string GetCurrentUser() => "WorkerService";

        public bool HasClaim(string claimValue) => false;
    }
}
