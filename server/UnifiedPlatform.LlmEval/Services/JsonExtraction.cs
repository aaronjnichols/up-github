using System;

namespace UnifiedPlatform.LlmEval.Services
{
    internal static class JsonExtraction
    {
        public static string ExtractJsonObject(string response)
        {
            var fencedStart = response.IndexOf("```json", StringComparison.OrdinalIgnoreCase);
            if (fencedStart >= 0)
            {
                fencedStart = response.IndexOf('{', fencedStart);
                var fencedEnd = response.IndexOf("```", fencedStart, StringComparison.Ordinal);
                if (fencedStart >= 0 && fencedEnd > fencedStart)
                {
                    return response[fencedStart..fencedEnd].Trim();
                }
            }

            var firstBrace = response.IndexOf('{');
            var lastBrace = response.LastIndexOf('}');
            if (firstBrace < 0 || lastBrace <= firstBrace)
            {
                throw new InvalidOperationException("No JSON object found in model response.");
            }

            return response[firstBrace..(lastBrace + 1)].Trim();
        }
    }
}
