using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Adapters;

public sealed class AzureOpenAiSdkAdapter : IExtractionModelAdapter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public IReadOnlyCollection<string> Aliases { get; } =
    [
        "azure_openai_sdk",
        "azure_openai_openai_sdk"
    ];

    public async Task<AdapterResult> ExecuteAsync(AdapterRequest request, CancellationToken cancellationToken = default)
    {
        var endpoint = NormalizeAzureEndpoint(request.Url);
        var url = $"{endpoint}chat/completions";

        using var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(Math.Max(1, request.RequestTimeoutSeconds))
        };

        var useMaxCompletionTokens = false;
        var forceDefaultTemperature = false;

        for (var attempt = 0; attempt < 5; attempt++)
        {
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);

            var payload = BuildPayload(request, useMaxCompletionTokens, forceDefaultTemperature);
            httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload, SerializerOptions), Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            try
            {
                response = await client.SendAsync(httpRequest, cancellationToken);
            }
            catch (TaskCanceledException ex)
            {
                return AdapterResult.Failure("network_error", ex.Message);
            }
            catch (HttpRequestException ex)
            {
                return AdapterResult.Failure("network_error", ex.Message);
            }

            var responseText = await response.Content.ReadAsStringAsync(cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var lowered = responseText.ToLowerInvariant();
                var canRetryMaxTokens = !useMaxCompletionTokens && lowered.Contains("max_tokens") &&
                    (lowered.Contains("unsupported parameter") || lowered.Contains("not supported") || lowered.Contains("must be less than or equal to") || (lowered.Contains("too large") && lowered.Contains("supports at most")));
                if (canRetryMaxTokens)
                {
                    useMaxCompletionTokens = true;
                    continue;
                }

                var canRetryTemperature = !forceDefaultTemperature && lowered.Contains("temperature") &&
                    (lowered.Contains("unsupported value") || lowered.Contains("does not support") || lowered.Contains("default (1) value is supported"));
                if (canRetryTemperature)
                {
                    forceDefaultTemperature = true;
                    continue;
                }

                var errorType = AdapterErrorClassifier.IsCapabilityError(responseText)
                    ? "provider_error"
                    : response.StatusCode == System.Net.HttpStatusCode.RequestEntityTooLarge || AdapterErrorClassifier.IsInputTooLargeText(responseText)
                        ? "input_too_large"
                        : "provider_error";

                return AdapterResult.Failure(errorType, responseText, responseText);
            }

            JsonElement root;
            try
            {
                using var document = JsonDocument.Parse(responseText);
                root = document.RootElement.Clone();
            }
            catch (JsonException ex)
            {
                return AdapterResult.Failure("parse_error", $"Unable to parse provider JSON: {ex.Message}", responseText);
            }

            var rawText = AdapterResponseParser.ExtractMessageContent(root);
            if (string.IsNullOrWhiteSpace(rawText))
            {
                return AdapterResult.Failure("parse_error", "No content found in provider response.", responseText);
            }

            var (parsed, parseError) = AdapterResponseParser.ParseResponsePayload(rawText);
            var (inputTokens, outputTokens) = AdapterResponseParser.ExtractUsageTokens(root);
            var finishReason = AdapterResponseParser.ExtractFinishReason(root);

            if (parsed is null)
            {
                return AdapterResult.Failure("parse_error", parseError, rawText) with
                {
                    FinishReason = finishReason,
                    InputTokenEstimate = inputTokens,
                    OutputTokenEstimate = outputTokens
                };
            }

            return new AdapterResult
            {
                Parsed = parsed,
                RawResponseText = rawText,
                FinishReason = finishReason,
                InputTokenEstimate = inputTokens,
                OutputTokenEstimate = outputTokens
            };
        }

        return AdapterResult.Failure("provider_error", "Failed to create chat completion after compatibility retries.");
    }

    private static object BuildPayload(AdapterRequest request, bool useMaxCompletionTokens, bool forceDefaultTemperature)
    {
        var userContent = new List<object>
        {
            new { type = "text", text = request.TaskPrompt }
        };

        foreach (var image in request.Images)
        {
            var encoded = Convert.ToBase64String(image.Data);
            userContent.Add(new
            {
                type = "image_url",
                image_url = new { url = $"data:{image.MediaType};base64,{encoded}" }
            });
        }

        var payload = new Dictionary<string, object?>
        {
            ["model"] = request.ModelId,
            ["messages"] = new object[]
            {
                new { role = "system", content = request.SystemPrompt },
                new { role = "user", content = userContent }
            },
            ["temperature"] = forceDefaultTemperature ? 1 : request.Temperature
        };

        if (useMaxCompletionTokens)
        {
            payload["max_completion_tokens"] = request.MaxTokens;
        }
        else
        {
            payload["max_tokens"] = request.MaxTokens;
        }

        if (!string.IsNullOrWhiteSpace(request.ReasoningEffort))
        {
            payload["reasoning_effort"] = request.ReasoningEffort;
        }

        if (string.Equals(request.ResponseFormat, "json_schema", StringComparison.OrdinalIgnoreCase))
        {
            payload["response_format"] = BuildJsonSchemaResponseFormat(request.OutputJsonSchema);
        }

        return payload;
    }

    private static string NormalizeAzureEndpoint(string endpoint)
    {
        var cleaned = (endpoint ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            throw new InvalidOperationException("Azure endpoint is empty.");
        }

        cleaned = cleaned.Split('?', 2)[0].TrimEnd('/');
        var lowered = cleaned.ToLowerInvariant();
        var marker = "/openai/deployments/";
        var markerIndex = lowered.IndexOf(marker, StringComparison.Ordinal);
        if (markerIndex >= 0)
        {
            cleaned = cleaned[..markerIndex];
            lowered = cleaned.ToLowerInvariant();
        }

        if (lowered.EndsWith("/openai/v1", StringComparison.Ordinal))
        {
            return cleaned + "/";
        }

        if (lowered.EndsWith("/openai", StringComparison.Ordinal))
        {
            return cleaned + "/v1/";
        }

        return cleaned + "/openai/v1/";
    }

    private static object BuildJsonSchemaResponseFormat(string outputJsonSchema)
    {
        using var schemaDoc = JsonDocument.Parse(outputJsonSchema);
        return new
        {
            type = "json_schema",
            json_schema = new
            {
                name = "runsheet_response",
                strict = true,
                schema = schemaDoc.RootElement.Clone()
            }
        };
    }
}
