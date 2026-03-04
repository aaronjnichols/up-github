using System.Text.Json;

namespace UnifiedPlatform.TextExtraction.Core.Adapters;

internal static class AdapterResponseParser
{
    public static string? ExtractMessageContent(JsonElement root)
    {
        if (!root.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0)
        {
            return null;
        }

        var first = choices[0];
        if (!first.TryGetProperty("message", out var message) || message.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (!message.TryGetProperty("content", out var content))
        {
            return null;
        }

        if (content.ValueKind == JsonValueKind.String)
        {
            return content.GetString();
        }

        if (content.ValueKind == JsonValueKind.Array)
        {
            var parts = new List<string>();
            foreach (var item in content.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object)
                {
                    continue;
                }

                if (item.TryGetProperty("type", out var type) && type.ValueKind == JsonValueKind.String &&
                    string.Equals(type.GetString(), "text", StringComparison.OrdinalIgnoreCase) &&
                    item.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                {
                    parts.Add(text.GetString() ?? string.Empty);
                }
            }

            return parts.Count == 0 ? null : string.Join("\n", parts).Trim();
        }

        return content.ToString();
    }

    public static string? ExtractFinishReason(JsonElement root)
    {
        if (!root.TryGetProperty("choices", out var choices) || choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0)
        {
            return null;
        }

        var first = choices[0];
        if (first.TryGetProperty("finish_reason", out var reason) && reason.ValueKind == JsonValueKind.String)
        {
            return reason.GetString();
        }

        return null;
    }

    public static (int? InputTokens, int? OutputTokens) ExtractUsageTokens(JsonElement root)
    {
        if (!root.TryGetProperty("usage", out var usage) || usage.ValueKind != JsonValueKind.Object)
        {
            return (null, null);
        }

        var input = TryGetInt(usage, "prompt_tokens");
        var output = TryGetInt(usage, "completion_tokens");
        return (input, output);
    }

    public static (TitleResearchExtractionResponse? Parsed, string? ParseError) ParseResponsePayload(string rawText)
    {
        var cleaned = rawText.Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            return (null, "Empty model response.");
        }

        if (cleaned.StartsWith("```", StringComparison.Ordinal))
        {
            cleaned = cleaned.Trim('`');
            cleaned = cleaned.Replace("json", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        }

        foreach (var candidate in BuildCandidates(cleaned))
        {
            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            try
            {
                using var doc = JsonDocument.Parse(candidate);
                string payloadText;

                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    payloadText = JsonSerializer.Serialize(new
                    {
                        schema_version = "1.0",
                        parcel_id = (string?)null,
                        records = doc.RootElement
                    });
                }
                else if (doc.RootElement.ValueKind == JsonValueKind.Object)
                {
                    payloadText = doc.RootElement.GetRawText();
                }
                else
                {
                    continue;
                }

                var parsed = JsonSerializer.Deserialize<TitleResearchExtractionResponse>(payloadText, JsonOptions.Default);
                if (parsed is not null)
                {
                    return (parsed, null);
                }
            }
            catch (JsonException)
            {
                // Try next candidate.
            }
        }

        return (null, "Could not parse JSON from model response.");
    }

    private static IEnumerable<string?> BuildCandidates(string cleaned)
    {
        yield return cleaned;
        yield return SliceBetween(cleaned, '{', '}');
        yield return SliceBetween(cleaned, '[', ']');
    }

    private static string? SliceBetween(string text, char startChar, char endChar)
    {
        var start = text.IndexOf(startChar);
        var end = text.LastIndexOf(endChar);
        if (start < 0 || end <= start)
        {
            return null;
        }

        return text[start..(end + 1)];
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
