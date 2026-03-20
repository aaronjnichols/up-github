using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnifiedPlatform.LlmEval.Models;

namespace UnifiedPlatform.LlmEval.Services
{
    internal sealed class VisionBenchmarkValidationService
    {
        private static readonly HashSet<string> SupportedOutputTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "string",
            "string[]",
            "date",
            "number"
        };

        private static readonly HashSet<string> SupportedMatchers = new(StringComparer.OrdinalIgnoreCase)
        {
            "normalized-string",
            "normalized-date",
            "normalized-number",
            "unordered-string-set-f1"
        };

        private static readonly HashSet<string> SupportedNormalizers = new(StringComparer.OrdinalIgnoreCase)
        {
            "trim",
            "collapse-whitespace",
            "ampersand-to-and",
            "lowercase",
            "strip-punctuation",
            "digits-only",
            "strip-leading-articles",
            "strip-leading-role-labels",
            "title-instrument-canonical"
        };

        private readonly VisionScoringService _scoringService;

        public VisionBenchmarkValidationService(VisionScoringService scoringService)
        {
            _scoringService = scoringService;
        }

        public VisionValidationSummary Validate(
            VisionBenchmarkDefinition benchmark,
            VisionDatasetManifest dataset,
            string imageRoot)
        {
            var issues = new List<string>();

            if (!string.Equals(benchmark.BenchmarkId, dataset.BenchmarkId, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add($"Benchmark id '{benchmark.BenchmarkId}' does not match dataset id '{dataset.BenchmarkId}'.");
            }

            if (benchmark.Fields.Count == 0)
            {
                issues.Add("Benchmark must define at least one field.");
            }

            foreach (var field in benchmark.Fields)
            {
                if (string.IsNullOrWhiteSpace(field.Name))
                {
                    issues.Add("Benchmark fields must all have a name.");
                    continue;
                }

                if (!SupportedOutputTypes.Contains(field.OutputType))
                {
                    issues.Add($"Field '{field.Name}' uses unsupported output type '{field.OutputType}'.");
                }

                if (!SupportedMatchers.Contains(field.Matcher))
                {
                    issues.Add($"Field '{field.Name}' uses unsupported matcher '{field.Matcher}'.");
                }

                foreach (var normalizer in field.Normalizers)
                {
                    if (!SupportedNormalizers.Contains(normalizer))
                    {
                        issues.Add($"Field '{field.Name}' uses unsupported normalizer '{normalizer}'.");
                    }
                }
            }

            foreach (var duplicate in benchmark.Fields
                         .GroupBy(field => field.Name, StringComparer.OrdinalIgnoreCase)
                         .Where(group => group.Count() > 1))
            {
                issues.Add($"Benchmark contains duplicate field '{duplicate.Key}'.");
            }

            if (!Directory.Exists(imageRoot))
            {
                issues.Add($"Image root does not exist: {imageRoot}");
            }

            foreach (var visionCase in dataset.Cases)
            {
                if (visionCase.Images.Count == 0)
                {
                    issues.Add($"Case '{visionCase.CaseId}' does not define any images.");
                }

                foreach (var image in visionCase.Images)
                {
                    var fullPath = Path.IsPathRooted(image) ? image : Path.Combine(imageRoot, image);
                    if (!File.Exists(fullPath))
                    {
                        issues.Add($"Case '{visionCase.CaseId}' references missing image '{fullPath}'.");
                    }
                }

                foreach (var field in benchmark.Fields)
                {
                    if (!visionCase.Truth.ContainsKey(field.Name))
                    {
                        issues.Add($"Case '{visionCase.CaseId}' is missing truth for field '{field.Name}'.");
                        continue;
                    }

                    try
                    {
                        _scoringService.ValidateTruthValue(field, visionCase.Truth[field.Name]);
                    }
                    catch (InvalidOperationException ex)
                    {
                        issues.Add($"Case '{visionCase.CaseId}' has invalid truth for field '{field.Name}': {ex.Message}");
                    }
                }

                foreach (var extraField in visionCase.Truth.Keys
                             .Where(fieldName => benchmark.Fields.All(field => !string.Equals(field.Name, fieldName, StringComparison.OrdinalIgnoreCase))))
                {
                    issues.Add($"Case '{visionCase.CaseId}' contains unknown truth field '{extraField}'.");
                }
            }

            var scoredCases = 0;
            foreach (var visionCase in dataset.Cases)
            {
                try
                {
                    var score = _scoringService.ScoreCase(benchmark, visionCase.CaseId, visionCase.Truth, visionCase.Truth);
                    if (Math.Abs(score.Score - 1) < 0.0001)
                    {
                        scoredCases++;
                    }
                    else
                    {
                        issues.Add($"Case '{visionCase.CaseId}' did not self-score to 100%.");
                    }
                }
                catch (InvalidOperationException ex)
                {
                    issues.Add($"Case '{visionCase.CaseId}' could not self-score: {ex.Message}");
                }
            }

            var selfScore = dataset.Cases.Count == 0 ? 0 : Math.Round(scoredCases * 100d / dataset.Cases.Count, 1);

            return new VisionValidationSummary
            {
                BenchmarkId = benchmark.BenchmarkId,
                Title = benchmark.Title,
                CaseCount = dataset.Cases.Count,
                SelfScore = selfScore,
                Passed = issues.Count == 0 && Math.Abs(selfScore - 100) < 0.0001,
                Issues = issues
            };
        }
    }
}
