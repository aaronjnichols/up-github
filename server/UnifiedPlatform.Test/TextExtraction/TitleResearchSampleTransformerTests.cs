namespace UnifiedPlatform.Test.TextExtraction;

[TestClass]
public class TitleResearchSampleTransformerTests
{
    [TestMethod]
    public void ApplyReceptionFromSampleId_WhenNumericSampleId_OverridesReception()
    {
        var payload = new TitleResearchExtractionResponse
        {
            SchemaVersion = "1.0",
            Records =
            [
                new TitleResearchRecord
                {
                    Instrument = "Patent",
                    Reception = null
                },
                new TitleResearchRecord
                {
                    Instrument = "Deed",
                    Reception = "999"
                }
            ]
        };

        var transformed = TitleResearchSampleTransformer.ApplyReceptionFromSampleId(payload, "105812");

        Assert.AreEqual("105812", transformed.Records[0].Reception);
        Assert.AreEqual("105812", transformed.Records[1].Reception);
    }

    [TestMethod]
    public void ApplyReceptionFromSampleId_WhenNonNumericSampleId_DoesNotOverride()
    {
        var payload = new TitleResearchExtractionResponse
        {
            SchemaVersion = "1.0",
            Records =
            [
                new TitleResearchRecord
                {
                    Instrument = "Patent",
                    Reception = "orig"
                }
            ]
        };

        var transformed = TitleResearchSampleTransformer.ApplyReceptionFromSampleId(payload, "abc");

        Assert.AreEqual("orig", transformed.Records[0].Reception);
    }
}
