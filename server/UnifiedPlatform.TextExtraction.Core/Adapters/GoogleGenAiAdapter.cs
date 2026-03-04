using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Adapters;

public sealed class GoogleGenAiAdapter : IExtractionModelAdapter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public IReadOnlyCollection<string> Aliases { get; } =
    [
        "google_genai",
        "gemini_google_genai",
        "google_gemini_sdk"
    ];

    public async Task<AdapterResult> ExecuteAsync(AdapterRequest request, CancellationToken cancellationToken = default)
    {
        var url = BuildGenerateContentUrl(request.Url, request.ModelId, request.ApiKey);

        using var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(Math.Max(1, request.RequestTimeoutSeconds))
        };

        var payload = BuildPayload(request);
        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, url)
        {
            Content = new StringContent(JsonSerializer.Serialize(payload, SerializerOptions), Encoding.UTF8, "application/json")
        };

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
            var errorType = AdapterErrorClassifier.IsInputTooLargeText(responseText)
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

        var rawText = ExtractText(root);
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return AdapterResult.Failure("parse_error", "No content found in provider response.", responseText);
        }

        var (parsed, parseError) = AdapterResponseParser.ParseResponsePayload(rawText);
        var finishReason = ExtractFinishReason(root);
        var (inputTokens, outputTokens) = ExtractUsageTokens(root);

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

    private static string BuildGenerateContentUrl(string endpoint, string modelId, string apiKey)
    {
        var cleaned = (endpoint ?? string.Empty).Trim().TrimEnd('/');
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            cleaned = "https://generativelanguage.googleapis.com";
        }

        return $"{cleaned}/v1beta/models/{modelId}:generateContent?key={Uri.EscapeDataString(apiKey)}";
    }

    private static object BuildPayload(AdapterRequest request)
    {
        var contents = new List<object>();
        foreach (var image in request.Images)
        {
            contents.Add(new
            {
                parts = new object[]
                {
                    new
                    {
                        inline_data = new
                        {
                            mime_type = image.MediaType,
                            data = Convert.ToBase64String(image.Data)
                        }
                    }
                }
            });
        }

        contents.Add(new
        {
            parts = new object[]
            {
                new { text = request.TaskPrompt }
            }
        });

        var generationConfig = new Dictionary<string, object?>
        {
            ["temperature"] = request.Temperature,
            ["maxOutputTokens"] = request.MaxTokens
        };

        if (string.Equals(request.ResponseFormat, "json_schema", StringComparison.OrdinalIgnoreCase))
        {
            generationConfig["responseMimeType"] = "application/json";
            generationConfig["responseSchema"] = BuildResponseSchema(request.OutputJsonSchema);
        }

        var payload = new Dictionary<string, object?>
        {
            ["contents"] = contents,
            ["systemInstruction"] = new
            {
                parts = new object[]
                {
                    new { text = request.SystemPrompt }
                }
            },
            ["generationConfig"] = generationConfig
        };

        if (!string.IsNullOrWhiteSpace(request.ReasoningEffort))
        {
            payload["thinkingConfig"] = new
            {
                thinkingLevel = request.ReasoningEffort.ToUpperInvariant()
            };
        }

        return payload;
    }

    private static JsonElement BuildResponseSchema(string outputJsonSchema)
    {
        using var schemaDoc = JsonDocument.Parse(outputJsonSchema);
        return schemaDoc.RootElement.Clone();
    }

    private static string? ExtractText(JsonElement root)
    {
        if (root.TryGetProperty("text", out var textValue) && textValue.ValueKind == JsonValueKind.String)
        {
            return textValue.GetString();
        }

        if (!root.TryGetProperty("candidates", out var candidates) || candidates.ValueKind != JsonValueKind.Array || candidates.GetArrayLength() == 0)
        {
            return null;
        }

        var first = candidates[0];
        if (!first.TryGetProperty("content", out var content) || content.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!content.TryGetProperty("parts", out var parts) || parts.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var segments = new List<string>();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.ValueKind == JsonValueKind.Object && part.TryGetProperty("text", out var partText) && partText.ValueKind == JsonValueKind.String)
            {
                segments.Add(partText.GetString() ?? string.Empty);
            }
        }

        return segments.Count == 0 ? null : string.Join("\n", segments).Trim();
    }

    private static string? ExtractFinishReason(JsonElement root)
    {
        if (!root.TryGetProperty("candidates", out var candidates) || candidates.ValueKind != JsonValueKind.Array || candidates.GetArrayLength() == 0)
        {
            return null;
        }

        var first = candidates[0];
        if (first.TryGetProperty("finishReason", out var finish) && finish.ValueKind == JsonValueKind.String)
        {
            return finish.GetString();
        }

        return null;
    }

    private static (int? InputTokens, int? OutputTokens) ExtractUsageTokens(JsonElement root)
    {
        if (!root.TryGetProperty("usageMetadata", out var usage) || usage.ValueKind != JsonValueKind.Object)
        {
            return (null, null);
        }

        var prompt = TryGetInt(usage, "promptTokenCount");
        var completion = TryGetInt(usage, "candidatesTokenCount");
        if (completion is null)
        {
            var total = TryGetInt(usage, "totalTokenCount");
            if (total is not null && prompt is not null)
            {
                completion = Math.Max(total.Value - prompt.Value, 0);
            }
        }

        return (prompt, completion);
    }

    private static int? TryGetInt(JsonElement element, string propertyName)
    {
        if (!element.TryGetProperty(propertyName, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number))
        {
            return number;
        }

        if (value.ValueKind == JsonValueKind.String && int.TryParse(value.GetString(), out number))
        {
            return number;
        }

        return null;
    }
}
