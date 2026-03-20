using System.Text.Json;
using UnifiedPlatform.LlmEval.Models;
using UnifiedPlatform.LlmEval.Services;

namespace UnifiedPlatform.Test.LlmEval;

[TestClass]
public class VisionScoringServiceTests
{
    [TestMethod]
    public void ParsePrediction_WhenFieldIsMissing_FillsDefaultValues()
    {
        var service = new VisionScoringService();
        var benchmark = CreateBenchmark();

        var parsed = service.ParsePrediction(
            """
            {
              "bookNumber": "123",
              "grantors": ["John Smith"]
            }
            """,
            benchmark);

        Assert.AreEqual("123", parsed["bookNumber"].GetString());
        Assert.AreEqual(JsonValueKind.Null, parsed["pageNumber"].ValueKind);
        Assert.AreEqual(0, parsed["grantees"].GetArrayLength());
    }

    [TestMethod]
    public void ParsePrediction_WhenUnknownFieldExists_Throws()
    {
        var service = new VisionScoringService();
        var benchmark = CreateBenchmark();

        Assert.ThrowsExactly<InvalidOperationException>(() => service.ParsePrediction(
            """
            {
              "bookNumber": "123",
              "unknownField": "oops"
            }
            """,
            benchmark));
    }

    [TestMethod]
    public void ScoreCase_UsesDeterministicFieldScoringAndWeighting()
    {
        var service = new VisionScoringService();
        var benchmark = CreateBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["bookNumber"] = VisionScoringService.CreateJsonElement("123"),
            ["pageNumber"] = VisionScoringService.CreateJsonElement("456"),
            ["grantors"] = VisionScoringService.CreateJsonElement(new[] { "John Smith", "Mary Smith" }),
            ["grantees"] = VisionScoringService.CreateJsonElement(new[] { "Acme Title Company LLC" })
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["bookNumber"] = VisionScoringService.CreateJsonElement("123"),
            ["pageNumber"] = VisionScoringService.CreateJsonElement("999"),
            ["grantors"] = VisionScoringService.CreateJsonElement(new[] { "John Smith", "Other Person" }),
            ["grantees"] = VisionScoringService.CreateJsonElement(Array.Empty<string>())
        };

        var result = service.ScoreCase(benchmark, "doc-001", truth, prediction);

        Assert.AreEqual(4, result.Fields.Count);
        Assert.AreEqual(1d, result.Fields.Single(field => field.Name == "bookNumber").Score);
        Assert.AreEqual(0d, result.Fields.Single(field => field.Name == "pageNumber").Score);
        Assert.AreEqual(0.5d, result.Fields.Single(field => field.Name == "grantors").Score);
        Assert.AreEqual(0d, result.Fields.Single(field => field.Name == "grantees").Score);
        Assert.AreEqual(0.375d, result.Score, 0.0001d);
    }

    [TestMethod]
    public void ScoreCase_WhenTruthTypeIsInvalid_Throws()
    {
        var service = new VisionScoringService();
        var benchmark = CreateBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["bookNumber"] = VisionScoringService.CreateJsonElement(new[] { "123" }),
            ["pageNumber"] = VisionScoringService.CreateJsonElement("456"),
            ["grantors"] = VisionScoringService.CreateJsonElement(new[] { "John Smith" }),
            ["grantees"] = VisionScoringService.CreateJsonElement(new[] { "Acme Title Company LLC" })
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["bookNumber"] = VisionScoringService.CreateJsonElement("123"),
            ["pageNumber"] = VisionScoringService.CreateJsonElement("456"),
            ["grantors"] = VisionScoringService.CreateJsonElement(new[] { "John Smith" }),
            ["grantees"] = VisionScoringService.CreateJsonElement(new[] { "Acme Title Company LLC" })
        };

        var error = Assert.ThrowsExactly<InvalidOperationException>(() => service.ScoreCase(benchmark, "doc-001", truth, prediction));

        StringAssert.Contains(error.Message, "Truth field 'bookNumber'");
    }

    [TestMethod]
    public void ScoreCase_WhenGrantorDiffersOnlyByLeadingArticle_MatchesAfterNormalization()
    {
        var service = new VisionScoringService();
        var benchmark = CreateScalarGrantorBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["grantor"] = VisionScoringService.CreateJsonElement("United States of America")
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["grantor"] = VisionScoringService.CreateJsonElement("The United States of America")
        };

        var result = service.ScoreCase(benchmark, "doc-001", truth, prediction);
        var field = result.Fields.Single(item => item.Name == "grantor");

        Assert.AreEqual(1d, field.Score);
        Assert.AreEqual("united states of america", field.NormalizedTruth!.Value.GetString());
        Assert.AreEqual("united states of america", field.NormalizedPrediction!.Value.GetString());
        Assert.AreEqual("Normalized values matched exactly.", field.MatchReason);
    }

    [TestMethod]
    public void ScoreCase_WhenGrantorDiffersOnlyBySpacedInitials_MatchesAfterNormalization()
    {
        var service = new VisionScoringService();
        var benchmark = CreateScalarGrantorBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["grantor"] = VisionScoringService.CreateJsonElement("A.T. Barrett, Jr.")
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["grantor"] = VisionScoringService.CreateJsonElement("A. T. Barrett, Jr.")
        };

        var result = service.ScoreCase(benchmark, "doc-001", truth, prediction);
        var field = result.Fields.Single(item => item.Name == "grantor");

        Assert.AreEqual(1d, field.Score);
        Assert.AreEqual("at barrett jr", field.NormalizedTruth!.Value.GetString());
        Assert.AreEqual("at barrett jr", field.NormalizedPrediction!.Value.GetString());
    }

    [TestMethod]
    public void ScoreCase_WhenGrantorContainsRealNameDifference_RemainsMismatch()
    {
        var service = new VisionScoringService();
        var benchmark = CreateScalarGrantorBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["grantor"] = VisionScoringService.CreateJsonElement("Jessie M. McBride, Administratrix of the estate of W.W. McBride")
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["grantor"] = VisionScoringService.CreateJsonElement("Jessie L. McBride, as administratrix of the estate of W. R. McBride")
        };

        var result = service.ScoreCase(benchmark, "doc-001", truth, prediction);
        var field = result.Fields.Single(item => item.Name == "grantor");

        Assert.AreEqual(0d, field.Score);
        Assert.AreEqual("Normalized values differed.", field.MatchReason);
    }

    [TestMethod]
    public void ScoreCase_WhenGranteeDiffersOnlyByCorporateSuffix_MatchesAfterNormalization()
    {
        var service = new VisionScoringService();
        var benchmark = CreateScalarGranteeBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["grantee"] = VisionScoringService.CreateJsonElement("Sinclair Oil & Gas Co.")
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["grantee"] = VisionScoringService.CreateJsonElement("Sinclair Oil & Gas Company")
        };

        var result = service.ScoreCase(benchmark, "doc-001", truth, prediction);
        var field = result.Fields.Single(item => item.Name == "grantee");

        Assert.AreEqual(1d, field.Score);
        Assert.AreEqual("sinclair oil and gas company", field.NormalizedTruth!.Value.GetString());
        Assert.AreEqual("sinclair oil and gas company", field.NormalizedPrediction!.Value.GetString());
    }

    [TestMethod]
    public void ScoreCase_WhenGranteeUsesCountyOfForm_MatchesAfterNormalization()
    {
        var service = new VisionScoringService();
        var benchmark = CreateScalarGranteeBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["grantee"] = VisionScoringService.CreateJsonElement("El Paso County")
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["grantee"] = VisionScoringService.CreateJsonElement("County of El Paso, Texas")
        };

        var result = service.ScoreCase(benchmark, "doc-001", truth, prediction);
        var field = result.Fields.Single(item => item.Name == "grantee");

        Assert.AreEqual(1d, field.Score);
        Assert.AreEqual("el paso county", field.NormalizedTruth!.Value.GetString());
        Assert.AreEqual("el paso county", field.NormalizedPrediction!.Value.GetString());
    }

    [TestMethod]
    public void ScoreCase_WhenGrantorDiffersOnlyByTrailingLocationAndCorporateTail_MatchesAfterNormalization()
    {
        var service = new VisionScoringService();
        var benchmark = CreateScalarGrantorBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["grantor"] = VisionScoringService.CreateJsonElement("The Federal Land Bank of Wichita")
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["grantor"] = VisionScoringService.CreateJsonElement("The Federal Land Bank of Wichita, Wichita, Kansas, a corporation")
        };

        var result = service.ScoreCase(benchmark, "doc-001", truth, prediction);
        var field = result.Fields.Single(item => item.Name == "grantor");

        Assert.AreEqual(1d, field.Score);
        Assert.AreEqual("federal land bank of wichita", field.NormalizedTruth!.Value.GetString());
        Assert.AreEqual("federal land bank of wichita", field.NormalizedPrediction!.Value.GetString());
    }

    [TestMethod]
    public void ScoreCase_WhenInstrumentVariantIsEquivalent_MatchesAfterCanonicalization()
    {
        var service = new VisionScoringService();
        var benchmark = CreateScalarInstrumentBenchmark();
        var truth = new Dictionary<string, JsonElement>
        {
            ["instrumentType"] = VisionScoringService.CreateJsonElement("Patent")
        };
        var prediction = new Dictionary<string, JsonElement>
        {
            ["instrumentType"] = VisionScoringService.CreateJsonElement("Patent Record")
        };

        var result = service.ScoreCase(benchmark, "doc-001", truth, prediction);
        var field = result.Fields.Single(item => item.Name == "instrumentType");

        Assert.AreEqual(1d, field.Score);
        Assert.AreEqual("patent", field.NormalizedTruth!.Value.GetString());
        Assert.AreEqual("patent", field.NormalizedPrediction!.Value.GetString());
    }

    private static VisionBenchmarkDefinition CreateBenchmark()
        => new()
        {
            BenchmarkId = "test-benchmark",
            Title = "Test benchmark",
            Fields =
            [
                new VisionFieldDefinition
                {
                    Name = "bookNumber",
                    OutputType = "string",
                    Matcher = "normalized-string",
                    Normalizers = ["trim", "digits-only"],
                    Weight = 1
                },
                new VisionFieldDefinition
                {
                    Name = "pageNumber",
                    OutputType = "string",
                    Matcher = "normalized-string",
                    Normalizers = ["trim", "digits-only"],
                    Weight = 1
                },
                new VisionFieldDefinition
                {
                    Name = "grantors",
                    OutputType = "string[]",
                    Matcher = "unordered-string-set-f1",
                    Normalizers = ["trim", "collapse-whitespace", "lowercase", "strip-punctuation"],
                    Weight = 1
                },
                new VisionFieldDefinition
                {
                    Name = "grantees",
                    OutputType = "string[]",
                    Matcher = "unordered-string-set-f1",
                    Normalizers = ["trim", "collapse-whitespace", "lowercase", "strip-punctuation"],
                    Weight = 1
                }
            ]
        };

    private static VisionBenchmarkDefinition CreateScalarGrantorBenchmark()
        => new()
        {
            BenchmarkId = "scalar-grantor-benchmark",
            Title = "Scalar grantor benchmark",
            Fields =
            [
                new VisionFieldDefinition
                {
                    Name = "grantor",
                    OutputType = "string",
                    Matcher = "normalized-string",
                    Normalizers = ["trim", "collapse-whitespace", "ampersand-to-and", "lowercase", "strip-punctuation", "strip-leading-role-labels", "strip-leading-articles"],
                    Weight = 1
                }
            ]
        };

    private static VisionBenchmarkDefinition CreateScalarGranteeBenchmark()
        => new()
        {
            BenchmarkId = "scalar-grantee-benchmark",
            Title = "Scalar grantee benchmark",
            Fields =
            [
                new VisionFieldDefinition
                {
                    Name = "grantee",
                    OutputType = "string",
                    Matcher = "normalized-string",
                    Normalizers = ["trim", "collapse-whitespace", "ampersand-to-and", "lowercase", "strip-punctuation", "strip-leading-role-labels", "strip-leading-articles"],
                    Weight = 1
                }
            ]
        };

    private static VisionBenchmarkDefinition CreateScalarInstrumentBenchmark()
        => new()
        {
            BenchmarkId = "scalar-instrument-benchmark",
            Title = "Scalar instrument benchmark",
            Fields =
            [
                new VisionFieldDefinition
                {
                    Name = "instrumentType",
                    OutputType = "string",
                    Matcher = "normalized-string",
                    Normalizers = ["trim", "collapse-whitespace", "ampersand-to-and", "lowercase", "strip-punctuation", "strip-leading-articles", "title-instrument-canonical"],
                    Weight = 1
                }
            ]
        };
}
