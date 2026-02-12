using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.ProjectFolderCreator.Worker.Services
{
    public class WorkerUserService : ICurrentUserService
    {
        public string UnknownUserName => "ProjectFolderCreatorWorker";

        public string GetCurrentUser() => "ProjectFolderCreatorWorker";

        public string GetCurrentUserId() => "ProjectFolderCreatorWorker";

        public Task<bool> IsInSecurityGroup(string securityGroupList) => Task.FromResult(false);
    }
}
