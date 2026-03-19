using System;
using System.Text;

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
            if (firstBrace < 0)
            {
                throw new InvalidOperationException("No JSON object found in model response.");
            }

            return ExtractBalancedJsonObject(response, firstBrace);
        }

        private static string ExtractBalancedJsonObject(string response, int startIndex)
        {
            var depth = 0;
            var inString = false;
            var isEscaped = false;
            var builder = new StringBuilder();

            for (var index = startIndex; index < response.Length; index++)
            {
                var ch = response[index];
                builder.Append(ch);

                if (isEscaped)
                {
                    isEscaped = false;
                    continue;
                }

                if (ch == '\\')
                {
                    isEscaped = true;
                    continue;
                }

                if (ch == '"')
                {
                    inString = !inString;
                    continue;
                }

                if (inString)
                {
                    continue;
                }

                if (ch == '{')
                {
                    depth++;
                }
                else if (ch == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return builder.ToString().Trim();
                    }
                }
            }

            throw new InvalidOperationException("No complete JSON object found in model response.");
        }
    }
}
