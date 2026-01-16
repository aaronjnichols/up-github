using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.ProjectFolderCreator.Worker.Services
{
    public class WorkerUserService : ICurrentUserService
    {
        public string UnknownUserName => "WorkerService";

        public string GetCurrentUser() => "WorkerService";

        public List<string> GetCurrentUserClaims() => [];

        public Task<bool> IsInSecurityGroup(string securityGroupList) => Task.FromResult(false);
    }
}
