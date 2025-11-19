using System;
using System.Threading;
using System.Threading.Tasks;
using RestSharp;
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
        public async Task<IndexServerExpandedViewModel?> GetIndexServer(string? indexServerName = null, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(indexServerName))
            {
                indexServerName = Environment.MachineName;
            }

            return await _restClient.GetAsync<IndexServerExpandedViewModel>($"indexservers/config/{indexServerName}");
        }

        /// <inheritdoc />
        public async Task<ServerFolderViewModel?> UpdateServerFolder(ServerFolderViewModel serverFolder, CancellationToken cancellationToken = default)
        {
            var request = new RestRequest($"serverfolders/{serverFolder.Id}", Method.Put);
            var json = System.Text.Json.JsonSerializer.Serialize(serverFolder);
            request.AddJsonBody(serverFolder);
            var response = await _restClient.ExecuteAsync<ServerFolderViewModel>(request, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return response.Data;
            }
            else
            {
                response.ThrowIfError();
                return null;
            }
        }
    }
}
