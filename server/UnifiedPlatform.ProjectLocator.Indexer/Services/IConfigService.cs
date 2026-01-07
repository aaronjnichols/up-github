using System.Threading;
using System.Threading.Tasks;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;

namespace UnifiedPlatform.ProjectLocator.Indexer.Services
{
    /// <summary>
    /// Configuration Service
    /// </summary>
    internal interface IConfigService
    {
        /// <summary>
        /// Gets the index server for the current server
        /// </summary>
        /// <param name="indexServerName">The name of the index server</param>
        /// <param name="cancellationToken">The cancellation token (optional)</param>
        Task<Result<IndexServerExpandedViewModel>> GetIndexServer(string? indexServerName = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Updates the specified server folder
        /// </summary>
        /// <param name="serverFolder">The server folder to update</param>
        /// <param name="cancellationToken">The cancellation token (optional)</param>
        Task<Result<ServerFolderViewModel>> UpdateServerFolder(ServerFolderViewModel serverFolder, CancellationToken cancellationToken = default);
    }
}
