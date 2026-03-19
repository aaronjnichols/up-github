using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class LmStudioClient
    {
        private readonly HttpClient _httpClient;
        private readonly string _endpoint;
        private readonly TimeSpan _defaultTimeout;

        public LmStudioClient(string endpoint, string? apiKey, TimeSpan timeout)
        {
            _endpoint = endpoint.TrimEnd('/');
            _defaultTimeout = timeout;
            _httpClient = new HttpClient
            {
                Timeout = Timeout.InfiniteTimeSpan
            };
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            }
        }

        public string Endpoint => _endpoint;

        public async Task<LlmCompletionResult> CompleteAsync(
            string model,
            string systemPrompt,
            string userPrompt,
            double temperature,
            int maxTokens,
            TimeSpan? timeout,
            CancellationToken cancellationToken)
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
            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(timeout ?? _defaultTimeout);

            var requestStartedAt = DateTimeOffset.Now;
            var stopwatch = Stopwatch.StartNew();
            using var response = await _httpClient.SendAsync(message, timeoutSource.Token).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(timeoutSource.Token).ConfigureAwait(false);
            stopwatch.Stop();
            var requestFinishedAt = DateTimeOffset.Now;
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(BuildRequestFailureMessage(model, response, body));
            }

            using var document = JsonDocument.Parse(body);
            var content = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString() ?? string.Empty;

            var promptTokens = TryGetUsageValue(document.RootElement, "prompt_tokens");
            var completionTokens = TryGetUsageValue(document.RootElement, "completion_tokens");
            var totalTokens = TryGetUsageValue(document.RootElement, "total_tokens");
            var completionSeconds = Math.Max(stopwatch.Elapsed.TotalSeconds, 0.001d);

            return new LlmCompletionResult
            {
                Content = content,
                PromptTokens = promptTokens,
                CompletionTokens = completionTokens,
                TotalTokens = totalTokens,
                CompletionSeconds = completionSeconds,
                TokensPerSecond = completionTokens > 0 ? Math.Round(completionTokens / completionSeconds, 2) : 0,
                StartedAt = requestStartedAt,
                FinishedAt = requestFinishedAt,
                PromptCharacters = systemPrompt.Length + userPrompt.Length,
                PromptLines = CountLines(systemPrompt) + CountLines(userPrompt),
                ResponseCharacters = content.Length,
                ResponseLines = CountLines(content)
            };
        }

        private static int CountLines(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return 0;
            }

            return value.Count(ch => ch == '\n') + 1;
        }

        private static int TryGetUsageValue(JsonElement root, string name)
        {
            if (!root.TryGetProperty("usage", out var usage))
            {
                return 0;
            }

            if (!usage.TryGetProperty(name, out var property))
            {
                return 0;
            }

            return property.ValueKind == JsonValueKind.Number && property.TryGetInt32(out var value) ? value : 0;
        }

        private string BuildRequestFailureMessage(string model, HttpResponseMessage response, string body)
        {
            var detail = ExtractErrorDetail(body);
            var status = $"{(int)response.StatusCode} ({response.ReasonPhrase})";
            return string.IsNullOrWhiteSpace(detail)
                ? $"Model request failed for '{model}' at '{_endpoint}': {status}."
                : $"Model request failed for '{model}' at '{_endpoint}': {status}. {detail}";
        }

        private static string? ExtractErrorDetail(string body)
        {
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(body);
                var root = document.RootElement;
                if (root.TryGetProperty("error", out var error))
                {
                    if (error.ValueKind == JsonValueKind.String)
                    {
                        return error.GetString();
                    }

                    if (error.ValueKind == JsonValueKind.Object)
                    {
                        if (error.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String)
                        {
                            return message.GetString();
                        }

                        if (error.TryGetProperty("code", out var code) && code.ValueKind == JsonValueKind.String)
                        {
                            return code.GetString();
                        }
                    }
                }

                if (root.TryGetProperty("message", out var rootMessage) && rootMessage.ValueKind == JsonValueKind.String)
                {
                    return rootMessage.GetString();
                }
            }
            catch (JsonException)
            {
            }

            var normalized = body.Replace("\r\n", " ", StringComparison.Ordinal).Trim();
            return normalized.Length <= 240 ? normalized : normalized[..240] + "...";
        }
    }
}
