namespace UnifiedPlatform.Test.TextExtraction;

[TestClass]
public class TitleResearchChunkMergerTests
{
    [TestMethod]
    public void MergeChunkPayloads_PrefersLaterRecordingFieldsAndEarlierDocumentDate()
    {
        var payloads = new List<TitleResearchExtractionResponse>
        {
            new()
            {
                SchemaVersion = "1.0",
                ParcelId = "p1",
                Records =
                [
                    new TitleResearchRecord
                    {
                        Instrument = "Patent",
                        Book = null,
                        Page = null,
                        Reception = null,
                        DocumentDate = "1916-12-18",
                        FilingDate = null,
                        Grantor = "United States",
                        Grantee = "Harriet McBride",
                        LegalDescription = "Lot 1",
                        Comments = "Subject to easement"
                    }
                ]
            },
            new()
            {
                SchemaVersion = "1.0",
                ParcelId = "p1",
                Records =
                [
                    new TitleResearchRecord
                    {
                        Instrument = "Patent",
                        Book = "155",
                        Page = "323",
                        Reception = "105812",
                        DocumentDate = null,
                        FilingDate = "1920-11-24",
                        Grantor = "United States of America",
                        Grantee = null,
                        LegalDescription = "T5N-R57W, Section 6: Lots 1-2",
                        Comments = "Filed for record."
                    }
                ]
            }
        };

        var merged = TitleResearchChunkMerger.MergeChunkPayloads(payloads);
        var record = merged.Records[0];

        Assert.AreEqual("155", record.Book);
        Assert.AreEqual("323", record.Page);
        Assert.AreEqual("105812", record.Reception);
        Assert.AreEqual("1920-11-24", record.FilingDate);
        Assert.AreEqual("1916-12-18", record.DocumentDate);
        Assert.AreEqual("United States of America", record.Grantor);
        Assert.AreEqual("T5N-R57W, Section 6: Lots 1-2", record.LegalDescription);
        Assert.AreEqual("Subject to easement | Filed for record.", record.Comments);
    }

    [TestMethod]
    public void MergeChunkPayloads_CompactsFractionalLegalDescription()
    {
        var payloads = new List<TitleResearchExtractionResponse>
        {
            new()
            {
                SchemaVersion = "1.0",
                ParcelId = "p1",
                Records =
                [
                    new TitleResearchRecord
                    {
                        Instrument = "Mortgage",
                        Book = "10",
                        Page = "20",
                        Reception = "500",
                        DocumentDate = "1950-01-01",
                        FilingDate = "1950-01-02",
                        Grantor = "A",
                        Grantee = "B",
                        LegalDescription = "T1N-R1W, Section 1: SE1/4 NW1/4, E1/2 SW1/4"
                    }
                ]
            }
        };

        var merged = TitleResearchChunkMerger.MergeChunkPayloads(payloads);
        var record = merged.Records[0];

        Assert.AreEqual("T1N-R1W, Section 1: SENW, E2SW", record.LegalDescription);
    }

    [TestMethod]
    public void MergeChunkPayloads_PreservesBoundingBoxesWithChunkPageOffsets()
    {
        var payloads = new List<TitleResearchExtractionResponse>
        {
            new()
            {
                SchemaVersion = "1.0",
                Records =
                [
                    new TitleResearchRecord
                    {
                        Instrument = "Patent",
                        DocumentDate = "1916-12-18",
                        Grantor = "United States of America",
                        LegalDescription = "T5N-R57W, Section 6: Lots 1-2",
                        FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                        {
                            ["instrument"] = new TitleResearchBoundingBox { Page = 1, X = 0.1, Y = 0.1, Width = 0.2, Height = 0.05 },
                            ["document_date"] = new TitleResearchBoundingBox { Page = 1, X = 0.2, Y = 0.2, Width = 0.2, Height = 0.05 },
                            ["grantor"] = new TitleResearchBoundingBox { Page = 1, X = 0.3, Y = 0.3, Width = 0.2, Height = 0.05 },
                            ["legal_description"] = new TitleResearchBoundingBox { Page = 1, X = 0.4, Y = 0.4, Width = 0.2, Height = 0.05 }
                        }
                    }
                ]
            },
            new()
            {
                SchemaVersion = "1.0",
                Records =
                [
                    new TitleResearchRecord
                    {
                        Instrument = "Patent",
                        Book = "155",
                        Page = "323",
                        Reception = "111",
                        FilingDate = "1920-11-24",
                        Grantee = "Harriet J. McBride",
                        FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                        {
                            ["instrument"] = new TitleResearchBoundingBox { Page = 1, X = 0.12, Y = 0.1, Width = 0.2, Height = 0.05 },
                            ["book"] = new TitleResearchBoundingBox { Page = 1, X = 0.8, Y = 0.1, Width = 0.1, Height = 0.05 },
                            ["page"] = new TitleResearchBoundingBox { Page = 1, X = 0.9, Y = 0.1, Width = 0.08, Height = 0.05 },
                            ["filing_date"] = new TitleResearchBoundingBox { Page = 1, X = 0.2, Y = 0.9, Width = 0.2, Height = 0.05 },
                            ["grantee"] = new TitleResearchBoundingBox { Page = 1, X = 0.2, Y = 0.25, Width = 0.2, Height = 0.05 }
                        }
                    }
                ]
            }
        };

        var merged = TitleResearchChunkMerger.MergeChunkPayloads(payloads, [0, 1]);
        var fieldBboxes = merged.Records[0].FieldBoundingBoxes!;

        Assert.AreEqual(1, fieldBboxes["document_date"]!.Page);
        Assert.AreEqual(2, fieldBboxes["book"]!.Page);
        Assert.AreEqual(2, fieldBboxes["page"]!.Page);
        Assert.AreEqual(2, fieldBboxes["filing_date"]!.Page);
        Assert.AreEqual(2, fieldBboxes["grantee"]!.Page);
        Assert.AreEqual(1, fieldBboxes["legal_description"]!.Page);
        Assert.AreEqual(0.8, fieldBboxes["book"]!.X1!.Value, 0.0001);
        Assert.AreEqual(0.1, fieldBboxes["book"]!.Y1!.Value, 0.0001);
        Assert.AreEqual(0.9, fieldBboxes["book"]!.X2!.Value, 0.0001);
        Assert.AreEqual(0.15, fieldBboxes["book"]!.Y2!.Value, 0.0001);
    }

    [TestMethod]
    public void MergeChunkPayloads_UsesCornerCoordinatesWhenPrimaryDimensionsMissing()
    {
        var payloads = new List<TitleResearchExtractionResponse>
        {
            new()
            {
                SchemaVersion = "1.0",
                Records =
                [
                    new TitleResearchRecord
                    {
                        Instrument = "Patent",
                        FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                        {
                            ["instrument"] = new TitleResearchBoundingBox
                            {
                                Page = 1,
                                X = 0,
                                Y = 0,
                                Width = 0,
                                Height = 0,
                                X1 = 10,
                                Y1 = 20,
                                X2 = 30,
                                Y2 = 60
                            }
                        }
                    }
                ]
            }
        };

        var merged = TitleResearchChunkMerger.MergeChunkPayloads(payloads);
        var box = merged.Records[0].FieldBoundingBoxes!["instrument"]!;

        Assert.AreEqual(10, box.X, 0.0001);
        Assert.AreEqual(20, box.Y, 0.0001);
        Assert.AreEqual(20, box.Width, 0.0001);
        Assert.AreEqual(40, box.Height, 0.0001);
        Assert.AreEqual(10, box.X1!.Value, 0.0001);
        Assert.AreEqual(20, box.Y1!.Value, 0.0001);
        Assert.AreEqual(30, box.X2!.Value, 0.0001);
        Assert.AreEqual(60, box.Y2!.Value, 0.0001);
    }

    [TestMethod]
    public void MergeChunkPayloads_NormalizesBookAndPagePrefixesToDigits()
    {
        var payloads = new List<TitleResearchExtractionResponse>
        {
            new()
            {
                Records =
                [
                    new TitleResearchRecord
                    {
                        Book = "B-412",
                        Page = "P98"
                    }
                ]
            }
        };

        var merged = TitleResearchChunkMerger.MergeChunkPayloads(payloads);
        var record = merged.Records[0];

        Assert.AreEqual("412", record.Book);
        Assert.AreEqual("98", record.Page);
    }
}
