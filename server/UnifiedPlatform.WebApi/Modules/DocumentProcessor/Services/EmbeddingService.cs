using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services
{
    public interface IEmbeddingService
    {
        Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default);
    }

    public class EmbeddingService : IEmbeddingService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<EmbeddingService> _logger;
        private readonly string _openAiApiKey;
        private readonly string _openAiEndpoint;
        private readonly string _openAiEmbeddingModel;

        public EmbeddingService(
            IHttpClientFactory httpClientFactory,
            IConfigurationService configurationService,
            ILogger<EmbeddingService> logger)
        {
            _httpClientFactory = httpClientFactory;
            _logger = logger;

            _openAiApiKey = configurationService.OpenAIConfig.ApiKey;
            _openAiEndpoint = configurationService.OpenAIConfig.EmbeddingEndpointUrl;
            _openAiEmbeddingModel = configurationService.OpenAIConfig.EmbeddingModel;
        }

        public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
        {
            try
            {
                using var client = _httpClientFactory.CreateClient();

                if (!string.IsNullOrWhiteSpace(_openAiApiKey))
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _openAiApiKey);

                var request = new
                {
                    input = text,
                    model = _openAiEmbeddingModel
                };

                var json = JsonSerializer.Serialize(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(_openAiEndpoint + "/embeddings", content, cancellationToken);

                if (!response.IsSuccessStatusCode)
                {
                    var error = await response.Content.ReadAsStringAsync(cancellationToken);
                    _logger.LogError("OpenAI API error: {StatusCode} - {Error}", response.StatusCode, error);
                    throw new Exception($"OpenAI API error: {response.StatusCode}");
                }

                var responseJson = await response.Content.ReadAsStringAsync(cancellationToken);
                var embeddingResponse = JsonSerializer.Deserialize<OpenAiEmbeddingResponse>(responseJson, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                var vector = embeddingResponse?.Data?.FirstOrDefault()?.Embedding;

                if (vector == null)
                {
                    throw new Exception("Failed to get embedding from OpenAI response.");
                }

                return vector.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Exception while calling OpenAI embeddings API.");
                throw;
            }
        }

        private class OpenAiEmbeddingResponse
        {
            public List<OpenAiEmbeddingData> Data { get; set; } = new();
        }

        private class OpenAiEmbeddingData
        {
            public List<float> Embedding { get; set; } = new();
        }
    }
}
