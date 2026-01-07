using System;
using System.Threading;
using System.Threading.Tasks;
using RestSharp;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;

namespace UnifiedPlatform.ProjectLocator.Indexer.Services
{
    internal class ConfigService : IConfigService
    {
        private readonly IRestClient _restClient;

        public ConfigService(string apiUrl, string apiKey)
        {
            _restClient = new RestClient(apiUrl);
            _restClient.AddDefaultHeader("X-Api-Key", apiKey);
        }

        /// <inheritdoc />
        public async Task<Result<IndexServerExpandedViewModel>> GetIndexServer(string? indexServerName = null, CancellationToken cancellationToken = default)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(indexServerName))
                {
                    indexServerName = Environment.MachineName;
                }

                var response = await _restClient.GetAsync<IndexServerExpandedViewModel>($"indexservers/config/{indexServerName}", cancellationToken);

                if (response == null)
                {
                    return Error.NotFound("IndexServer", indexServerName);
                }

                return Result.Success(response);
            }
            catch (Exception ex)
            {
                return Error.Internal(ex.Message);
            }
        }

        /// <inheritdoc />
        public async Task<Result<ServerFolderViewModel>> UpdateServerFolder(ServerFolderViewModel serverFolder, CancellationToken cancellationToken = default)
        {
            try
            {
                var request = new RestRequest($"serverfolders/{serverFolder.Id}", Method.Put);
                request.AddJsonBody(serverFolder);
                var response = await _restClient.ExecuteAsync<ServerFolderViewModel>(request, cancellationToken);

                if (response.IsSuccessStatusCode && response.Data != null)
                {
                    return Result.Success(response.Data);
                }

                return Error.Internal(response.ErrorMessage ?? "Unable to update server folder.");
            }
            catch (Exception ex)
            {
                return Error.Internal(ex.Message);
            }
        }
    }
}
