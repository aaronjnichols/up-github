using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class LmStudioClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _endpoint;

        public LmStudioClient(string endpoint, string? apiKey, TimeSpan timeout)
        {
            _endpoint = endpoint.TrimEnd('/');
            _httpClient = new HttpClient
            {
                Timeout = timeout
            };
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            }
        }

        public string Endpoint => _endpoint;

        public async Task<string> CompleteAsync(
            string model,
            string systemPrompt,
            string userPrompt,
            double temperature,
            int maxTokens)
        {
            var request = new
            {
                model,
                temperature,
                max_tokens = maxTokens,
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                }
            };

            var json = JsonSerializer.Serialize(request);
            using var message = new HttpRequestMessage(HttpMethod.Post, $"{_endpoint}/chat/completions");
            message.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(message).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            using var document = JsonDocument.Parse(body);
            var content = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return content ?? string.Empty;
        }
    }
}
