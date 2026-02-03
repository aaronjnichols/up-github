using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.ProjectFolderCreator.Worker.Services
{
    public class WorkerUserService : ICurrentUserService
    {
        public string UnknownUserName => "WorkerService";

        public string GetCurrentUser() => "WorkerService";

        public string GetCurrentUserId() => "WorkerService";

        public Task<bool> IsInAnySecurityGroup(IEnumerable<string> securityGroups) => Task.FromResult(false);
    }
}
