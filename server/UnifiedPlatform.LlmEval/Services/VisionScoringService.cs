using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class VisionScoringService
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = true
        };

        private static readonly Regex WhitespaceRegex = new(@"\s+", RegexOptions.Compiled);
        private static readonly Regex LeadingArticleRegex = new(@"^(the|a|an)\s+", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex LeadingRoleLabelRegex = new(@"^(plaintiff|defendant|grantor|grantee|mortgagor|mortgagee|assignor|assignee)\s+", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex CorporateQualifierRegex = new(@"\ba corporation$", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex CompanySuffixRegex = new(@"\bco\b", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex CorporationSuffixRegex = new(@"\bcorp\b", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex CorporationPluralRegex = new(@"\bcorporations\b", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex IncorporatedSuffixRegex = new(@"\bincorporated$", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private static readonly Regex RepeatedOfLocationRegex = new(@"^(?<core>.+\bof\s+(?<city>[a-z]+(?:\s+[a-z]+)?))\s+\k<city>\s+(?<state>[a-z]+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex TrailingOfLocationRegex = new(@"^(?<core>.+?)\s+of\s+(?<city>[a-z]+(?:\s+[a-z]+)?)\s+(?<state>[a-z]+)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly HashSet<string> KnownLocationTailStates = new(StringComparer.Ordinal)
        {
            "arizona",
            "california",
            "colorado",
            "kansas",
            "texas",
            "wyoming"
        };

        public Dictionary<string, JsonElement> ParsePrediction(string response, VisionBenchmarkDefinition benchmark)
        {
            var json = JsonExtraction.ExtractJsonObject(response);
            using var document = JsonDocument.Parse(json);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                throw new InvalidOperationException("Vision response must be a JSON object.");
            }

            var result = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
            var unknownFields = new List<string>();

            foreach (var property in document.RootElement.EnumerateObject())
            {
                var field = benchmark.Fields.FirstOrDefault(x => string.Equals(x.Name, property.Name, StringComparison.OrdinalIgnoreCase));
                if (field is null)
                {
                    unknownFields.Add(property.Name);
                    continue;
                }

                result[field.Name] = CoerceFieldValue(field, property.Value, allowStringArrayPromotion: true, "Prediction");
            }

            if (unknownFields.Count > 0)
            {
                throw new InvalidOperationException($"Vision response included unknown fields: {string.Join(", ", unknownFields)}");
            }

            foreach (var field in benchmark.Fields)
            {
                if (!result.ContainsKey(field.Name))
                {
                    result[field.Name] = CreateMissingElement(field);
                }
            }

            return result;
        }

        public void ValidateTruthValue(VisionFieldDefinition field, JsonElement value)
        {
            _ = CoerceFieldValue(field, value, allowStringArrayPromotion: false, "Truth");
        }

        public VisionCaseResult ScoreCase(
            VisionBenchmarkDefinition benchmark,
            string caseId,
            IReadOnlyDictionary<string, JsonElement> truth,
            IReadOnlyDictionary<string, JsonElement> prediction)
        {
            var caseResult = new VisionCaseResult
            {
                CaseId = caseId,
                Parsed = true
            };

            var totalWeight = benchmark.Fields.Sum(field => Math.Max(field.Weight, 0));
            var weightedScore = 0d;

            foreach (var field in benchmark.Fields)
            {
                var truthValue = truth.TryGetValue(field.Name, out var rawTruth)
                    ? CoerceFieldValue(field, rawTruth, allowStringArrayPromotion: false, "Truth")
                    : CreateMissingElement(field);
                var predictionValue = prediction.TryGetValue(field.Name, out var rawPrediction)
                    ? CoerceFieldValue(field, rawPrediction, allowStringArrayPromotion: true, "Prediction")
                    : CreateMissingElement(field);
                var fieldScore = ScoreField(field, truthValue, predictionValue);
                caseResult.Fields.Add(fieldScore);
                weightedScore += fieldScore.Score * Math.Max(field.Weight, 0);
            }

            caseResult.Score = totalWeight <= 0
                ? 0
                : Math.Round(weightedScore / totalWeight, 4);

            foreach (var pair in prediction)
            {
                caseResult.Prediction[pair.Key] = pair.Value.Clone();
            }

            return caseResult;
        }

        public List<VisionFieldAggregate> BuildFieldAggregates(VisionBenchmarkDefinition benchmark, IReadOnlyList<VisionCaseResult> cases)
            => benchmark.Fields
                .Select(field => new VisionFieldAggregate
                {
                    Name = field.Name,
                    CaseCount = cases.Count,
                    AverageScore = cases.Count == 0
                        ? 0
                        : Math.Round(cases.Average(caseResult => caseResult.Fields.First(score => string.Equals(score.Name, field.Name, StringComparison.OrdinalIgnoreCase)).Score) * 100, 1)
                })
                .ToList();

        public string SerializePrediction(IDictionary<string, JsonElement> prediction)
            => JsonSerializer.Serialize(prediction, JsonOptions);

        public static JsonElement CreateJsonElement(object? value)
        {
            using var document = JsonDocument.Parse(JsonSerializer.Serialize(value, JsonOptions));
            return document.RootElement.Clone();
        }

        private static JsonElement CoerceFieldValue(
            VisionFieldDefinition field,
            JsonElement value,
            bool allowStringArrayPromotion,
            string sourceLabel)
        {
            if (value.ValueKind == JsonValueKind.Null)
            {
                return CreateMissingElement(field);
            }

            return field.OutputType.ToLowerInvariant() switch
                {
                "string" or "date" => value.ValueKind == JsonValueKind.String
                    ? value.Clone()
                    : throw new InvalidOperationException($"{sourceLabel} field '{field.Name}' must be a JSON string or null."),
                "number" => value.ValueKind is JsonValueKind.Number or JsonValueKind.String
                    ? value.Clone()
                    : throw new InvalidOperationException($"{sourceLabel} field '{field.Name}' must be a JSON number, string, or null."),
                "string[]" => CoerceStringArray(field, value, allowStringArrayPromotion, sourceLabel),
                _ => throw new InvalidOperationException($"Unsupported output type '{field.OutputType}' for field '{field.Name}'.")
            };
        }

        private static JsonElement CoerceStringArray(VisionFieldDefinition field, JsonElement value, bool allowStringArrayPromotion, string sourceLabel)
        {
            if (value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in value.EnumerateArray())
                {
                    if (item.ValueKind != JsonValueKind.String)
                    {
                        throw new InvalidOperationException($"{sourceLabel} field '{field.Name}' must contain only strings.");
                    }
                }

                return value.Clone();
            }

            if (allowStringArrayPromotion && value.ValueKind == JsonValueKind.String)
            {
                var item = value.GetString();
                return CreateJsonElement(string.IsNullOrWhiteSpace(item) ? Array.Empty<string>() : new[] { item });
            }

            throw new InvalidOperationException(allowStringArrayPromotion
                ? $"{sourceLabel} field '{field.Name}' must be an array of strings, a string, or null."
                : $"{sourceLabel} field '{field.Name}' must be an array of strings or null.");
        }

        private static JsonElement CreateMissingElement(VisionFieldDefinition field)
            => field.OutputType.Equals("string[]", StringComparison.OrdinalIgnoreCase)
                ? CreateJsonElement(Array.Empty<string>())
                : CreateJsonElement(null);

        private VisionFieldScore ScoreField(VisionFieldDefinition field, JsonElement truth, JsonElement prediction)
        {
            var comparison = field.Matcher.ToLowerInvariant() switch
            {
                "normalized-string" => ScoreScalarString(field, truth, prediction),
                "normalized-date" => ScoreNormalizedDate(field, truth, prediction),
                "normalized-number" => ScoreNormalizedNumber(field, truth, prediction),
                "unordered-string-set-f1" => ScoreUnorderedStringSet(field, truth, prediction),
                _ => throw new InvalidOperationException($"Unsupported matcher '{field.Matcher}' for field '{field.Name}'.")
            };

            return new VisionFieldScore
            {
                Name = field.Name,
                Matcher = field.Matcher,
                OutputType = field.OutputType,
                Weight = field.Weight,
                Score = Math.Round(comparison.Score, 4),
                Truth = truth.Clone(),
                Prediction = prediction.Clone(),
                NormalizedTruth = CreateJsonElement(comparison.NormalizedTruth),
                NormalizedPrediction = CreateJsonElement(comparison.NormalizedPrediction),
                MatchReason = comparison.MatchReason
            };
        }

        private FieldComparisonResult ScoreScalarString(VisionFieldDefinition field, JsonElement truth, JsonElement prediction)
        {
            var truthValue = NormalizeString(field, truth);
            var predictionValue = NormalizeString(field, prediction);
            return ScoreMissingAware(truthValue, predictionValue);
        }

        private FieldComparisonResult ScoreNormalizedDate(VisionFieldDefinition field, JsonElement truth, JsonElement prediction)
        {
            var truthValue = NormalizeDate(field, truth);
            var predictionValue = NormalizeDate(field, prediction);
            return ScoreMissingAware(truthValue, predictionValue);
        }

        private FieldComparisonResult ScoreNormalizedNumber(VisionFieldDefinition field, JsonElement truth, JsonElement prediction)
        {
            var truthValue = NormalizeNumber(field, truth);
            var predictionValue = NormalizeNumber(field, prediction);
            return ScoreMissingAware(truthValue, predictionValue);
        }

        private FieldComparisonResult ScoreUnorderedStringSet(VisionFieldDefinition field, JsonElement truth, JsonElement prediction)
        {
            var truthValues = NormalizeStringSet(field, truth);
            var predictionValues = NormalizeStringSet(field, prediction);

            if (truthValues.Count == 0 && predictionValues.Count == 0)
            {
                return new FieldComparisonResult(1, Array.Empty<string>(), Array.Empty<string>(), "Both values were missing after normalization.");
            }

            if (truthValues.Count == 0 || predictionValues.Count == 0)
            {
                return new FieldComparisonResult(
                    0,
                    SortNormalizedSet(truthValues),
                    SortNormalizedSet(predictionValues),
                    "Only one side produced normalized values.");
            }

            var truePositives = predictionValues.Intersect(truthValues, StringComparer.Ordinal).Count();
            if (truePositives == 0)
            {
                return new FieldComparisonResult(
                    0,
                    SortNormalizedSet(truthValues),
                    SortNormalizedSet(predictionValues),
                    "No normalized values overlapped.");
            }

            var score = 2d * truePositives / (predictionValues.Count + truthValues.Count);
            return new FieldComparisonResult(
                score,
                SortNormalizedSet(truthValues),
                SortNormalizedSet(predictionValues),
                $"Matched {truePositives} normalized value(s); deterministic F1 = {score:F3}.");
        }

        private static FieldComparisonResult ScoreMissingAware(string? truthValue, string? predictionValue)
        {
            if (string.IsNullOrWhiteSpace(truthValue) && string.IsNullOrWhiteSpace(predictionValue))
            {
                return new FieldComparisonResult(1, null, null, "Both values were missing after normalization.");
            }

            if (string.IsNullOrWhiteSpace(truthValue) || string.IsNullOrWhiteSpace(predictionValue))
            {
                return new FieldComparisonResult(0, truthValue, predictionValue, "Only one side produced a normalized value.");
            }

            return string.Equals(truthValue, predictionValue, StringComparison.Ordinal)
                ? new FieldComparisonResult(1, truthValue, predictionValue, "Normalized values matched exactly.")
                : new FieldComparisonResult(0, truthValue, predictionValue, "Normalized values differed.");
        }

        private static string? NormalizeString(VisionFieldDefinition field, JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            if (value.ValueKind != JsonValueKind.String)
            {
                throw new InvalidOperationException($"Field '{field.Name}' must be a string for scoring, but received {value.ValueKind}.");
            }

            var text = value.GetString();

            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            foreach (var normalizer in field.Normalizers)
            {
                text = ApplyNormalizer(text, normalizer);
            }

            if (RequiresPartyCanonicalization(field))
            {
                text = CanonicalizePartyName(text);
            }

            return string.IsNullOrWhiteSpace(text) ? null : text;
        }

        private static HashSet<string> NormalizeStringSet(VisionFieldDefinition field, JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Null)
            {
                return new HashSet<string>(StringComparer.Ordinal);
            }

            if (value.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidOperationException($"Field '{field.Name}' must be an array for scoring, but received {value.ValueKind}.");
            }

            return value.EnumerateArray()
                .Select(item => item.GetString())
                .Select(item => item is null ? null : ApplyNormalizers(item, field.Normalizers))
                .Select(item => item is null || !RequiresPartyCanonicalization(field) ? item : CanonicalizePartyName(item))
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Select(item => item!)
                .ToHashSet(StringComparer.Ordinal);
        }

        private static string? NormalizeDate(VisionFieldDefinition field, JsonElement value)
        {
            var text = NormalizeString(field, value);
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var parsed)
                || DateTime.TryParse(text, CultureInfo.GetCultureInfo("en-US"), DateTimeStyles.AllowWhiteSpaces, out parsed))
            {
                return parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            return text;
        }

        private static string? NormalizeNumber(VisionFieldDefinition field, JsonElement value)
        {
            if (value.ValueKind == JsonValueKind.Number)
            {
                return value.GetRawText();
            }

            if (value.ValueKind != JsonValueKind.String && value.ValueKind != JsonValueKind.Null)
            {
                throw new InvalidOperationException($"Field '{field.Name}' must be a number, string, or null for scoring, but received {value.ValueKind}.");
            }

            var text = NormalizeString(field, value);
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var candidate = text.Replace(",", string.Empty, StringComparison.Ordinal);
            return decimal.TryParse(candidate, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed)
                ? parsed.ToString("0.############################", CultureInfo.InvariantCulture)
                : candidate;
        }

        private static string ApplyNormalizers(string value, IReadOnlyList<string> normalizers)
        {
            var result = value;
            foreach (var normalizer in normalizers)
            {
                result = ApplyNormalizer(result, normalizer);
            }

            return result;
        }

        private static string ApplyNormalizer(string value, string normalizer)
            => normalizer.ToLowerInvariant() switch
            {
                "trim" => value.Trim(),
                "collapse-whitespace" => WhitespaceRegex.Replace(value.Trim(), " "),
                "ampersand-to-and" => NormalizeWhitespace(value.Replace("&", " and ", StringComparison.Ordinal)),
                "lowercase" => value.ToLowerInvariant(),
                "strip-punctuation" => new string(value.Where(ch => !char.IsPunctuation(ch)).ToArray()),
                "digits-only" => new string(value.Where(char.IsDigit).ToArray()),
                "strip-leading-articles" => StripLeadingArticles(value),
                "strip-leading-role-labels" => StripLeadingRoleLabels(value),
                "title-instrument-canonical" => CanonicalizeTitleInstrument(value),
                _ => value
            };

        private static string[] SortNormalizedSet(HashSet<string> values)
            => values.OrderBy(value => value, StringComparer.Ordinal).ToArray();

        private static string NormalizeWhitespace(string value)
            => WhitespaceRegex.Replace(value.Trim(), " ");

        private static string StripLeadingArticles(string value)
        {
            var normalized = NormalizeWhitespace(value);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return normalized;
            }

            var match = LeadingArticleRegex.Match(normalized);
            if (!match.Success)
            {
                return normalized;
            }

            var article = match.Groups[1].Value;
            if (!article.Equals("a", StringComparison.OrdinalIgnoreCase))
            {
                return NormalizeWhitespace(normalized[match.Length..]);
            }

            var remainder = NormalizeWhitespace(normalized[match.Length..]);
            var firstToken = remainder.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
            return firstToken is not null && firstToken.Length == 1
                ? normalized
                : remainder;
        }

        private static string StripLeadingRoleLabels(string value)
        {
            var result = value.Trim();
            string prior;
            do
            {
                prior = result;
                result = NormalizeWhitespace(LeadingRoleLabelRegex.Replace(result, string.Empty));
                result = StripLeadingArticles(result);
            }
            while (!string.Equals(prior, result, StringComparison.Ordinal));

            return result;
        }

        private static string CanonicalizeTitleInstrument(string value)
        {
            var normalized = NormalizeWhitespace(value);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return normalized;
            }

            if (normalized.Contains("assignment", StringComparison.Ordinal) && normalized.Contains("oil", StringComparison.Ordinal) && normalized.Contains("gas", StringComparison.Ordinal) && normalized.Contains("lease", StringComparison.Ordinal))
            {
                return "assignment of oil and gas lease";
            }

            if (normalized.Contains("patent", StringComparison.Ordinal))
            {
                return "patent";
            }

            if (normalized.Contains("release", StringComparison.Ordinal) && normalized.Contains("deed of trust", StringComparison.Ordinal))
            {
                return "release of deed of trust";
            }

            if (normalized.Contains("partial", StringComparison.Ordinal) && normalized.Contains("release", StringComparison.Ordinal) && normalized.Contains("mortgage", StringComparison.Ordinal))
            {
                return "partial release of mortgage";
            }

            if (normalized.Contains("release", StringComparison.Ordinal) && normalized.Contains("mortgage", StringComparison.Ordinal))
            {
                return "release of mortgage";
            }

            if (normalized.Contains("deed of trust", StringComparison.Ordinal))
            {
                return "deed of trust";
            }

            if (normalized.Contains("oil", StringComparison.Ordinal) && normalized.Contains("gas", StringComparison.Ordinal) && normalized.Contains("lease", StringComparison.Ordinal))
            {
                return "oil and gas lease";
            }

            if (normalized.Contains("mortgage", StringComparison.Ordinal))
            {
                return "mortgage";
            }

            return normalized;
        }

        private static bool RequiresPartyCanonicalization(VisionFieldDefinition field)
            => field.Name.Contains("grantor", StringComparison.OrdinalIgnoreCase)
                || field.Name.Contains("grantee", StringComparison.OrdinalIgnoreCase);

        private static string CanonicalizePartyName(string value)
        {
            var normalized = NormalizeWhitespace(value);
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return normalized;
            }

            normalized = CompactInitialRuns(normalized);
            normalized = CanonicalizeCountyEntity(normalized);
            normalized = CanonicalizeCorporateSuffixes(normalized);
            normalized = StripRepeatedTrailingLocation(normalized);
            normalized = StripTrailingLocationTail(normalized);
            return NormalizeWhitespace(normalized);
        }

        private static string CompactInitialRuns(string value)
        {
            var tokens = value.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (tokens.Length == 0)
            {
                return value;
            }

            var normalizedTokens = new List<string>(tokens.Length);
            for (var index = 0; index < tokens.Length; index++)
            {
                if (tokens[index].Length == 1 && char.IsLetter(tokens[index][0]))
                {
                    var start = index;
                    while (index + 1 < tokens.Length && tokens[index + 1].Length == 1 && char.IsLetter(tokens[index + 1][0]))
                    {
                        index++;
                    }

                    if (index > start)
                    {
                        normalizedTokens.Add(string.Concat(tokens[start..(index + 1)]));
                        continue;
                    }
                }

                normalizedTokens.Add(tokens[index]);
            }

            return string.Join(' ', normalizedTokens);
        }

        private static string CanonicalizeCountyEntity(string value)
        {
            const string countyOfPrefix = "county of ";
            if (!value.StartsWith(countyOfPrefix, StringComparison.Ordinal))
            {
                return value;
            }

            var remainderTokens = value[countyOfPrefix.Length..]
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();
            if (remainderTokens.Count == 0)
            {
                return value;
            }

            TrimKnownLocationTail(remainderTokens);
            return remainderTokens.Count == 0 ? value : string.Join(' ', remainderTokens) + " county";
        }

        private static string CanonicalizeCorporateSuffixes(string value)
        {
            var normalized = CompanySuffixRegex.Replace(value, "company");
            normalized = CorporationPluralRegex.Replace(normalized, "corporation");
            normalized = CorporationSuffixRegex.Replace(normalized, "corporation");
            normalized = normalized.Replace("corporation company", "company", StringComparison.Ordinal);

            normalized = IncorporatedSuffixRegex.Replace(normalized, string.Empty);

            if (CorporateQualifierRegex.IsMatch(normalized))
            {
                normalized = CorporateQualifierRegex.Replace(normalized, string.Empty);
            }

            return NormalizeWhitespace(normalized);
        }

        private static string StripRepeatedTrailingLocation(string value)
        {
            var match = RepeatedOfLocationRegex.Match(value);
            if (!match.Success)
            {
                return value;
            }

            var state = match.Groups["state"].Value;
            return KnownLocationTailStates.Contains(state)
                ? NormalizeWhitespace(match.Groups["core"].Value)
                : value;
        }

        private static string StripTrailingLocationTail(string value)
        {
            var match = TrailingOfLocationRegex.Match(value);
            if (!match.Success)
            {
                return value;
            }

            if (!KnownLocationTailStates.Contains(match.Groups["state"].Value))
            {
                return value;
            }

            var core = NormalizeWhitespace(match.Groups["core"].Value);
            return core.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Length < 3
                ? value
                : core;
        }

        private static void TrimKnownLocationTail(List<string> tokens)
        {
            while (tokens.Count > 0 && KnownLocationTailStates.Contains(tokens[^1]))
            {
                tokens.RemoveAt(tokens.Count - 1);
            }
        }

        private sealed record FieldComparisonResult(double Score, object? NormalizedTruth, object? NormalizedPrediction, string MatchReason);
    }
}
