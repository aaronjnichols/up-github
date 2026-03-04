namespace UnifiedPlatform.TextExtraction.Core.Adapters;

internal static class AdapterErrorClassifier
{
    public static bool IsInputTooLargeText(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        var lowered = message.ToLowerInvariant();
        var terms = new[]
        {
            "too large",
            "too big",
            "maximum limit",
            "request entity too large",
            "payload too large",
            "exceeds limit",
            "image size",
            "max image"
        };

        return terms.Any(lowered.Contains);
    }

    public static bool IsCapabilityError(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return false;
        }

        var lowered = message.ToLowerInvariant();
        var capabilityTerms = new[] { "image", "vision", "multimodal", "image_url", "input_image", "modality" };
        var unsupportedTerms = new[] { "unsupported", "not support", "does not support", "text-only", "not enabled", "not available" };

        return capabilityTerms.Any(lowered.Contains) && unsupportedTerms.Any(lowered.Contains);
    }

    public static string NormalizeErrorType(string? errorType, string? errorMessage)
    {
        var normalized = (errorType ?? string.Empty).Trim().ToLowerInvariant();
        if (normalized is "input_too_large" or "provider_error" or "network_error" or "parse_error" or "chunk_error")
        {
            return normalized;
        }

        if (IsInputTooLargeText(errorMessage ?? string.Empty))
        {
            return "input_too_large";
        }

        return normalized switch
        {
            "client_error" => "provider_error",
            "capability_error" => "provider_error",
            "http_error" => "provider_error",
            "response_json_error" => "parse_error",
            _ => "provider_error"
        };
    }
}
