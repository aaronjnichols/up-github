using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public interface IProjectFolderCreatorService
    {
        /// <summary>
        /// Retrieves a list of recently queued project folder entries.
        /// </summary>
        /// <param name="skip">The number of entries to skip before starting to collect the results. Must be greater than or equal to 0.</param>
        /// <param name="take">The maximum number of entries to return. Must be greater than 0.</param>
        /// <returns>A list of recently queued project folder entries. The list may be empty if no entries are available.</returns>
        Task<List<ProjectFolderCreatorProjectFolderQueueEntry>> GetRecentlyQueuedProjectFolders(int skip = 0, int take = 1000);

        /// <summary>
        /// Retrieves the log for a specific project folder queue entry by its Id.
        /// </summary>
        /// <param name="id">The Id of the project folder queue entry.</param>
        /// <returns>The log content for the specified project folder queue entry, or an empty string if not found.</returns>
        Task<string> GetProjectFolderQueueEntryLog(int id);

        /// <summary>
        /// Queues a request to create a new project folder based on the specified parameters.
        /// </summary>
        /// <param name="createProjectFolderRequest">An object containing the details required to create the project folder. Cannot be null.</param>
        /// <returns><see langword="true"/> if the request was successfully queued; otherwise, <see langword="false"/>.</returns>
        Task<bool> QueueCreateProjectFolder(CreateProjectFolderRequest createProjectFolderRequest);
    }
}
