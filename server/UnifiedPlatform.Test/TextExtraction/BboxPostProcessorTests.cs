namespace UnifiedPlatform.Test.TextExtraction;

[TestClass]
public class BboxPostProcessorTests
{
    [TestMethod]
    public void NormalizePayloadFieldBboxes_ConvertsScale1000ToNormalized()
    {
        var payload = new TitleResearchExtractionResponse
        {
            SchemaVersion = "1.0",
            Records =
            [
                new TitleResearchRecord
                {
                    FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                    {
                        ["instrument"] = new TitleResearchBoundingBox
                        {
                            Page = 1,
                            X = 345,
                            Y = 68,
                            Width = 315,
                            Height = 18,
                            X1 = 345,
                            Y1 = 68,
                            X2 = 660,
                            Y2 = 86
                        }
                    }
                }
            ]
        };

        var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(payload);
        var box = normalized.Payload!.Records[0].FieldBoundingBoxes!["instrument"]!;

        Assert.AreEqual(0.345, box.X, 0.0001);
        Assert.AreEqual(0.068, box.Y, 0.0001);
        Assert.AreEqual(0.315, box.Width, 0.0001);
        Assert.AreEqual(0.018, box.Height, 0.0001);
        Assert.AreEqual(0.345, box.X1!.Value, 0.0001);
        Assert.AreEqual(0.068, box.Y1!.Value, 0.0001);
        Assert.AreEqual(0.66, box.X2!.Value, 0.0001);
        Assert.AreEqual(0.086, box.Y2!.Value, 0.0001);
        Assert.AreEqual(1, normalized.Warnings.Count);
    }

    [TestMethod]
    public void NormalizePayloadFieldBboxes_ConvertsMixedScale1000Components()
    {
        var payload = new TitleResearchExtractionResponse
        {
            Records =
            [
                new TitleResearchRecord
                {
                    FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                    {
                        ["page"] = new TitleResearchBoundingBox
                        {
                            Page = 1,
                            X = 0.815,
                            Y = 0.025,
                            Width = 0.045,
                            Height = 0.02
                        },
                        ["instrument"] = new TitleResearchBoundingBox
                        {
                            Page = 1,
                            X = 0.362,
                            Y = 70,
                            Width = 0.15,
                            Height = 0.015
                        }
                    }
                }
            ]
        };

        var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(payload);
        var box = normalized.Payload!.Records[0].FieldBoundingBoxes!["instrument"]!;

        Assert.AreEqual(0.362, box.X, 0.0001);
        Assert.AreEqual(0.07, box.Y, 0.0001);
        Assert.AreEqual(0.15, box.Width, 0.0001);
        Assert.AreEqual(0.015, box.Height, 0.0001);
        Assert.AreEqual(1, normalized.Warnings.Count);
    }

    [TestMethod]
    public void NormalizePayloadFieldBboxes_ConvertsScale1000OutlierInNormalizedRecord()
    {
        var payload = new TitleResearchExtractionResponse
        {
            Records =
            [
                new TitleResearchRecord
                {
                    FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                    {
                        ["book"] = new TitleResearchBoundingBox
                        {
                            Page = 1,
                            X = 0.835,
                            Y = 0.02,
                            Width = 0.05,
                            Height = 0.02
                        },
                        ["instrument"] = new TitleResearchBoundingBox
                        {
                            Page = 1,
                            X = 345,
                            Y = 68,
                            Width = 315,
                            Height = 18
                        }
                    }
                }
            ]
        };

        var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(payload);
        var box = normalized.Payload!.Records[0].FieldBoundingBoxes!["instrument"]!;

        Assert.AreEqual(0.345, box.X, 0.0001);
        Assert.AreEqual(0.068, box.Y, 0.0001);
        Assert.AreEqual(0.315, box.Width, 0.0001);
        Assert.AreEqual(0.018, box.Height, 0.0001);
        Assert.AreEqual(1, normalized.Warnings.Count);
        StringAssert.Contains(normalized.Warnings[0], "outlier");
    }

    [TestMethod]
    public void NormalizePayloadFieldBboxes_LeavesAlreadyNormalizedBoxesUnchanged()
    {
        var payload = new TitleResearchExtractionResponse
        {
            Records =
            [
                new TitleResearchRecord
                {
                    FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                    {
                        ["instrument"] = new TitleResearchBoundingBox
                        {
                            Page = 1,
                            X = 0.2,
                            Y = 0.3,
                            Width = 0.1,
                            Height = 0.1
                        }
                    }
                }
            ]
        };

        var normalized = BboxPostProcessor.NormalizePayloadFieldBboxes(payload);
        var box = normalized.Payload!.Records[0].FieldBoundingBoxes!["instrument"]!;

        Assert.AreEqual(0.2, box.X, 0.0001);
        Assert.AreEqual(0.3, box.Y, 0.0001);
        Assert.AreEqual(0.1, box.Width, 0.0001);
        Assert.AreEqual(0.1, box.Height, 0.0001);
        Assert.AreEqual(0, normalized.Warnings.Count);
    }
}
