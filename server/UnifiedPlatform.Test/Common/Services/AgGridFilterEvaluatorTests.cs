using System.Text.Json;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test.Common.Services;

[TestClass]
public class AgGridFilterEvaluatorTests
{
    private sealed class TestRow
    {
        public string? Client { get; set; }
        public decimal Contract { get; set; }
        public DateOnly? StageDate { get; set; }
    }

    [TestMethod]
    public void ApplyFilters_NumberFilterWithNumericOperand_AppliesComparison()
    {
        var rows = new List<TestRow>
        {
            new() { Contract = 4500m },
            new() { Contract = 6000m },
        };
        var filterModel = ParseFilterModel("""
            {
              "contract": {
                "filterType": "number",
                "type": "greaterThan",
                "filter": 5000
              }
            }
            """);
        var results = AgGridFilterEvaluator.ApplyFilters(
            rows,
            filterModel,
            new Dictionary<string, Func<TestRow, object?>>
            {
                ["contract"] = x => x.Contract,
            });

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual(6000m, results[0].Contract);
    }

    [TestMethod]
    public void ApplyFilters_NumberCombinedFilterWithAndOperator_AppliesBothConditions()
    {
        var rows = new List<TestRow>
        {
            new() { Contract = 4500m },
            new() { Contract = 6000m },
            new() { Contract = 12000m },
        };
        var filterModel = ParseFilterModel("""
            {
              "contract": {
                "filterType": "number",
                "operator": "AND",
                "condition1": {
                  "filterType": "number",
                  "type": "greaterThan",
                  "filter": 5000
                },
                "condition2": {
                  "filterType": "number",
                  "type": "lessThan",
                  "filter": 10000
                }
              }
            }
            """);
        var results = AgGridFilterEvaluator.ApplyFilters(
            rows,
            filterModel,
            new Dictionary<string, Func<TestRow, object?>>
            {
                ["contract"] = x => x.Contract,
            });

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual(6000m, results[0].Contract);
    }

    [TestMethod]
    public void ApplyFilters_NumberCombinedFilterWithConditionsArray_AppliesBothConditions()
    {
        var rows = new List<TestRow>
        {
            new() { Contract = 4500m },
            new() { Contract = 6000m },
            new() { Contract = 12000m },
        };
        var filterModel = ParseFilterModel("""
            {
              "contract": {
                "filterType": "number",
                "operator": "AND",
                "conditions": [
                  {
                    "filterType": "number",
                    "type": "greaterThan",
                    "filter": 5000
                  },
                  {
                    "filterType": "number",
                    "type": "lessThan",
                    "filter": 10000
                  }
                ]
              }
            }
            """);
        var results = AgGridFilterEvaluator.ApplyFilters(
            rows,
            filterModel,
            new Dictionary<string, Func<TestRow, object?>>
            {
                ["contract"] = x => x.Contract,
            });

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual(6000m, results[0].Contract);
    }

    [TestMethod]
    public void ApplyFilters_TextBlankFilter_ReturnsOnlyBlankRows()
    {
        var rows = new List<TestRow>
        {
            new() { Client = null },
            new() { Client = "" },
            new() { Client = "Atwell" },
        };
        var filterModel = ParseFilterModel("""
            {
              "client": {
                "filterType": "text",
                "type": "blank"
              }
            }
            """);
        var results = AgGridFilterEvaluator.ApplyFilters(
            rows,
            filterModel,
            new Dictionary<string, Func<TestRow, object?>>
            {
                ["client"] = x => x.Client,
            });

        Assert.AreEqual(2, results.Count);
        Assert.IsTrue(results.All(x => string.IsNullOrWhiteSpace(x.Client)));
    }

    [TestMethod]
    public void ApplyFilters_DateNotBlankFilter_ReturnsOnlyRowsWithDates()
    {
        var rows = new List<TestRow>
        {
            new() { StageDate = null },
            new() { StageDate = new DateOnly(2026, 3, 8) },
        };
        var filterModel = ParseFilterModel("""
            {
              "stageDate": {
                "filterType": "date",
                "type": "notBlank"
              }
            }
            """);
        var results = AgGridFilterEvaluator.ApplyFilters(
            rows,
            filterModel,
            new Dictionary<string, Func<TestRow, object?>>
            {
                ["stageDate"] = x => x.StageDate,
            });

        Assert.AreEqual(1, results.Count);
        Assert.AreEqual(new DateOnly(2026, 3, 8), results[0].StageDate);
    }

    private static Dictionary<string, JsonElement> ParseFilterModel(string filterModelJson)
    {
        using var jsonDocument = JsonDocument.Parse(filterModelJson);
        return jsonDocument.RootElement.EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.Clone());
    }
}
