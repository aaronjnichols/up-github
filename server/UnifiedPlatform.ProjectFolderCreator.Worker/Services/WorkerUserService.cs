using UnifiedPlatform.Models.Services;

namespace UnifiedPlatform.ProjectFolderCreator.Worker.Services
{
    public class WorkerUserService : ICurrentUserService
    {
        public string GetCurrentUser() => "ProjectFolderCreatorWorker";
    }
}
