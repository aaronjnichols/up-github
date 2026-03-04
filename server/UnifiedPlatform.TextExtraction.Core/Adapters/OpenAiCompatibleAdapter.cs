using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using UnifiedPlatform.Common.Services.TextExtraction;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Adapters;

public sealed class OpenAiCompatibleAdapter : IExtractionModelAdapter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public IReadOnlyCollection<string> Aliases { get; } =
    [
        "openai_compatible",
        "lmstudio_openai_compatible",
        "openai_compatible_api"
    ];

    public async Task<AdapterResult> ExecuteAsync(AdapterRequest request, CancellationToken cancellationToken = default)
    {
        var url = BuildChatCompletionsUrl(request.Url);

        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(Math.Max(1, request.RequestTimeoutSeconds))
        };

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url);
        httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey);

        var payload = BuildPayload(request);
        httpRequest.Content = new StringContent(JsonSerializer.Serialize(payload, SerializerOptions), Encoding.UTF8, "application/json");

        HttpResponseMessage httpResponse;
        try
        {
            httpResponse = await httpClient.SendAsync(httpRequest, cancellationToken);
        }
        catch (TaskCanceledException ex)
        {
            return AdapterResult.Failure("network_error", ex.Message);
        }
        catch (HttpRequestException ex)
        {
            return AdapterResult.Failure("network_error", ex.Message);
        }

        var responseText = await httpResponse.Content.ReadAsStringAsync(cancellationToken);
        if (!httpResponse.IsSuccessStatusCode)
        {
            var errorType = (httpResponse.StatusCode == System.Net.HttpStatusCode.RequestEntityTooLarge || AdapterErrorClassifier.IsInputTooLargeText(responseText))
                ? "input_too_large"
                : "provider_error";

            return AdapterResult.Failure(errorType, FormatHttpError(httpResponse, responseText), responseText);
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
            InputTokenEstimate = inputTokens,
            OutputTokenEstimate = outputTokens,
            FinishReason = finishReason
        };
    }

    private static string BuildChatCompletionsUrl(string baseUrl)
    {
        var trimmed = (baseUrl ?? string.Empty).Trim().TrimEnd('/');
        if (trimmed.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        return $"{trimmed}/chat/completions";
    }

    private static object BuildPayload(AdapterRequest request)
    {
        var userContent = new List<object>
        {
            new { type = "text", text = request.TaskPrompt }
        };

        foreach (var image in request.Images)
        {
            var encoded = Convert.ToBase64String(image.Data);
            var dataUrl = $"data:{image.MediaType};base64,{encoded}";
            userContent.Add(new
            {
                type = "image_url",
                image_url = new { url = dataUrl }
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
            ["max_tokens"] = request.MaxTokens,
            ["temperature"] = request.Temperature
        };

        if (string.Equals(request.ResponseFormat, "json_schema", StringComparison.OrdinalIgnoreCase))
        {
            payload["response_format"] = BuildJsonSchemaResponseFormat(request.OutputJsonSchema);
        }

        var endpoint = request.Url.Trim().ToLowerInvariant();
        if (endpoint.Contains("openrouter.ai") && !string.IsNullOrWhiteSpace(request.ReasoningEffort))
        {
            payload["extra_body"] = new
            {
                reasoning = new
                {
                    enabled = true,
                    effort = request.ReasoningEffort
                }
            };
        }

        return payload;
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

    private static string FormatHttpError(HttpResponseMessage response, string responseText)
    {
        var body = responseText;
        if (body.Length > 4000)
        {
            body = body[..4000] + "...<truncated>";
        }

        return $"HTTP {(int)response.StatusCode} {response.ReasonPhrase} for {response.RequestMessage?.RequestUri}; body={body}";
    }
}
