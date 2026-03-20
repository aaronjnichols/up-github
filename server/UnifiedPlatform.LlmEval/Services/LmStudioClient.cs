using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class LmStudioClient
    {
        private const int MaxTransientAttempts = 3;
        private readonly HttpClient _httpClient;
        private readonly string _endpoint;
        private readonly TimeSpan _defaultTimeout;

        public LmStudioClient(string endpoint, string? apiKey, TimeSpan timeout, HttpMessageHandler? httpMessageHandler = null)
        {
            _endpoint = endpoint.TrimEnd('/');
            _defaultTimeout = timeout;
            _httpClient = httpMessageHandler is null
                ? new HttpClient()
                : new HttpClient(httpMessageHandler);
            _httpClient.Timeout = Timeout.InfiniteTimeSpan;
            if (!string.IsNullOrWhiteSpace(apiKey))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
            }
        }

        public string Endpoint => _endpoint;

        public Task<LlmCompletionResult> CompleteAsync(
            string model,
            string systemPrompt,
            string userPrompt,
            double temperature,
            int maxTokens,
            TimeSpan? timeout,
            CancellationToken cancellationToken,
            object? responseFormat = null)
            => SendAsync(
                model,
                temperature,
                maxTokens,
                new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                },
                systemPrompt,
                userPrompt,
                timeout,
                cancellationToken,
                responseFormat);

        public Task<LlmCompletionResult> CompleteWithImagesAsync(
            string model,
            string systemPrompt,
            string userPrompt,
            IReadOnlyList<string> imagePaths,
            double temperature,
            int maxTokens,
            TimeSpan? timeout,
            CancellationToken cancellationToken,
            object? responseFormat = null)
        {
            if (imagePaths.Count == 0)
            {
                throw new InvalidOperationException("Vision requests must include at least one image.");
            }

            var userContent = new List<object>
            {
                new
                {
                    type = "text",
                    text = userPrompt
                }
            };

            foreach (var imagePath in imagePaths)
            {
                userContent.Add(new
                {
                    type = "image_url",
                    image_url = new
                    {
                        url = BuildDataUrl(imagePath)
                    }
                });
            }

            return SendAsync(
                model,
                temperature,
                maxTokens,
                new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userContent }
                },
                systemPrompt,
                userPrompt,
                timeout,
                cancellationToken,
                responseFormat);
        }

        private async Task<LlmCompletionResult> SendAsync(
            string model,
            double temperature,
            int maxTokens,
            object messages,
            string systemPrompt,
            string userPrompt,
            TimeSpan? timeout,
            CancellationToken cancellationToken,
            object? responseFormat = null)
        {
            var request = new Dictionary<string, object?>
            {
                ["model"] = model,
                ["temperature"] = temperature,
                ["max_tokens"] = maxTokens,
                ["messages"] = messages
            };

            if (responseFormat is not null)
            {
                request["response_format"] = responseFormat;
            }

            var json = JsonSerializer.Serialize(request);
            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(timeout ?? _defaultTimeout);

            var requestStartedAt = DateTimeOffset.Now;
            var stopwatch = Stopwatch.StartNew();
            HttpResponseMessage? response = null;
            var body = string.Empty;

            for (var attempt = 1; attempt <= MaxTransientAttempts; attempt++)
            {
                using var message = new HttpRequestMessage(HttpMethod.Post, $"{_endpoint}/chat/completions");
                message.Content = new StringContent(json, Encoding.UTF8, "application/json");

                response = await _httpClient.SendAsync(message, timeoutSource.Token).ConfigureAwait(false);
                body = await response.Content.ReadAsStringAsync(timeoutSource.Token).ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    break;
                }

                if (attempt >= MaxTransientAttempts || !IsTransientFailure(response.StatusCode))
                {
                    break;
                }

                response.Dispose();
                response = null;
                await Task.Delay(GetRetryDelay(attempt), timeoutSource.Token).ConfigureAwait(false);
            }

            stopwatch.Stop();
            var requestFinishedAt = DateTimeOffset.Now;

            if (response is null)
            {
                throw new InvalidOperationException($"Model request failed for '{model}' at '{_endpoint}': no response received.");
            }

            using (response)
            {
                if (!response.IsSuccessStatusCode)
                {
                    throw new InvalidOperationException(BuildRequestFailureMessage(model, response, body));
                }

                using var document = JsonDocument.Parse(body);
                var content = ExtractMessageContent(document.RootElement);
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
        }

        private static string BuildDataUrl(string imagePath)
        {
            if (!File.Exists(imagePath))
            {
                throw new FileNotFoundException($"Could not find image: {imagePath}");
            }

            var extension = Path.GetExtension(imagePath).ToLowerInvariant();
            var mimeType = extension switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                _ => throw new InvalidOperationException($"Unsupported image extension '{extension}' for '{imagePath}'.")
            };

            var bytes = File.ReadAllBytes(imagePath);
            return $"data:{mimeType};base64,{Convert.ToBase64String(bytes)}";
        }

        private static string ExtractMessageContent(JsonElement root)
        {
            var content = root
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content");

            if (content.ValueKind == JsonValueKind.String)
            {
                return content.GetString() ?? string.Empty;
            }

            if (content.ValueKind == JsonValueKind.Array)
            {
                var parts = content.EnumerateArray()
                    .Select(item =>
                    {
                        if (item.ValueKind == JsonValueKind.String)
                        {
                            return item.GetString();
                        }

                        if (item.ValueKind == JsonValueKind.Object
                            && item.TryGetProperty("text", out var text)
                            && text.ValueKind == JsonValueKind.String)
                        {
                            return text.GetString();
                        }

                        return null;
                    })
                    .Where(item => !string.IsNullOrWhiteSpace(item))
                    .Select(item => item!);
                var joined = string.Join(Environment.NewLine, parts);
                return string.IsNullOrWhiteSpace(joined) ? content.GetRawText() : joined;
            }

            if (content.ValueKind == JsonValueKind.Object)
            {
                return content.GetRawText();
            }

            return string.Empty;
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

        private static bool IsTransientFailure(HttpStatusCode statusCode)
            => statusCode == HttpStatusCode.RequestTimeout
            || statusCode == HttpStatusCode.TooManyRequests
            || statusCode == HttpStatusCode.InternalServerError
            || statusCode == HttpStatusCode.BadGateway
            || statusCode == HttpStatusCode.ServiceUnavailable
            || statusCode == HttpStatusCode.GatewayTimeout;

        private static TimeSpan GetRetryDelay(int attempt)
            => attempt switch
            {
                1 => TimeSpan.FromSeconds(2),
                2 => TimeSpan.FromSeconds(5),
                _ => TimeSpan.FromSeconds(10)
            };
    }
}
