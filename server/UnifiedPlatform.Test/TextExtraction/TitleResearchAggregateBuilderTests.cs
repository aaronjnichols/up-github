namespace UnifiedPlatform.Test.TextExtraction;

[TestClass]
public class TitleResearchAggregateBuilderTests
{
    [TestMethod]
    public void Build_AggregatesAllRecordsAcrossSamples()
    {
        var sample1 = new TitleResearchExtractionResponse
        {
            SchemaVersion = "1.0",
            ParcelId = "p1",
            Records =
            [
                new TitleResearchRecord { Instrument = "A", Reception = "105812" }
            ]
        };

        var sample2 = new TitleResearchExtractionResponse
        {
            SchemaVersion = "1.0",
            ParcelId = null,
            Records =
            [
                new TitleResearchRecord { Instrument = "B", Reception = "98840" }
            ]
        };

        var aggregate = TitleResearchAggregateBuilder.Build([sample1, sample2]);

        Assert.AreEqual("1.0", aggregate.SchemaVersion);
        Assert.AreEqual("p1", aggregate.ParcelId);
        Assert.AreEqual(2, aggregate.Records.Count);
        Assert.AreEqual("A", aggregate.Records[0].Instrument);
        Assert.AreEqual("B", aggregate.Records[1].Instrument);
    }
}
