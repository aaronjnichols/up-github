using System.Reflection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UnifiedPlatform.Common.Services.TitleResearch;
using UnifiedPlatform.Models.TitleResearchSchema;
using UnifiedPlatform.Service.Models.TitleResearch;
using UnifiedPlatform.Service.Services.TitleResearch;
using UnifiedPlatform.Service.Workers;

namespace UnifiedPlatform.Test.Service;

[TestClass]
public class TitleResearchWorkerTests
{
    [TestMethod]
    public void GetNotificationUsername_WhenRequestWasModifiedByAdmin_PrefersRequestOwner()
    {
        var request = new TitleResearchRequest
        {
            CreatedBy = "owner",
            ModifiedBy = "admin",
            Name = "Request 1",
            Status = "COMPLETED"
        };

        var result = InvokePrivateStatic<string?>(nameof(TitleResearchWorker), "GetNotificationUsername", request);

        Assert.AreEqual("owner", result);
    }

    [TestMethod]
    public void BuildReviewReadyEmailBody_WhenRequestCompleted_DoesNotPromiseImmediateRunsheetDownload()
    {
        const string requestLink = "https://portal.atwell.com/title-research/requests/42";

        var body = InvokePrivateStatic<string>(nameof(TitleResearchWorker), "BuildReviewReadyEmailBody", requestLink);

        StringAssert.Contains(body, "Your Request Is Ready to Review");
        StringAssert.Contains(body, "Review My Request");
        StringAssert.Contains(body, "The Excel runsheet will be available after all reviewable files are marked as reviewed.");
        Assert.IsFalse(body.Contains("runsheet is now available for download", StringComparison.OrdinalIgnoreCase));
        Assert.IsFalse(body.Contains("download the Excel runsheet", StringComparison.OrdinalIgnoreCase));
    }

    [TestMethod]
    public void PlanBatches_WhenLargePdfExceedsMaxPages_SplitsIntoOverlappingWindows()
    {
        var pages = Enumerable.Range(1, 11)
            .Select(pageNumber => new TitleResearchPreparedPage(pageNumber, [1], "image/png", 1, 1000, false))
            .ToList();

        var batches = TitleResearchPayloadPlanner.PlanBatches(
            pages,
            new TitleResearchPayloadOptions(10, 1, 100, 1_000_000, 2200, 80));

        Assert.AreEqual(2, batches.Count);
        Assert.AreEqual("1-10", batches[0].Range);
        Assert.AreEqual("10-11", batches[1].Range);
    }

    [TestMethod]
    public void PreparePage_WhenImageExceedsLongSideLimit_CompactsToJpeg()
    {
        var bytes = CreatePngBytes(200, 100);

        var page = TitleResearchPayloadPlanner.PreparePage(
            bytes,
            "image/png",
            1,
            new TitleResearchPayloadOptions(10, 1, 100, 1_000_000, 100, 80));

        Assert.AreEqual("image/jpeg", page.MediaType);
        Assert.IsTrue(page.UsedCompaction);
        Assert.IsTrue(page.LongSidePixels <= 100);
    }

    [TestMethod]
    public void MergeBatchResults_WhenBatchesProduceMultipleFragments_ReturnsSingleRecord()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Reception = "123",
                    Instrument = "DEED",
                    Book = "12",
                    Page = "7",
                    DocumentDate = null,
                    Grantor = "Alice",
                    Grantee = null
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Reception = "999",
                    Instrument = "LEASE",
                    Book = "99",
                    Page = "28",
                    DocumentDate = "2026-01-01",
                    Grantee = "Bob",
                    Comments = "Merged record"
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });

        Assert.AreEqual(1, merged.Records?.Count);
        Assert.AreEqual("7", merged.Records?.Single().Page);
        Assert.AreEqual("DEED", merged.Records?.Single().Instrument);
        Assert.AreEqual("12", merged.Records?.Single().Book);
        Assert.AreEqual("123", merged.Records?.Single().Reception);
        Assert.AreEqual("Alice", merged.Records?.Single().Grantor);
        Assert.AreEqual("Bob", merged.Records?.Single().Grantee);
        Assert.AreEqual("Merged record", merged.Records?.Single().Comments);
    }

    [TestMethod]
    public void MergeBatchResults_WhenLaterBatchHasUnrelatedPreferredFieldConflicts_KeepsFirstDetectedValuesAndBboxes()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Reception = "123",
                    Instrument = "DEED",
                    Book = "12",
                    Page = "34",
                    DocumentDate = "2026-01-01",
                    FilingDate = "2026-01-02",
                    FieldBboxes = new FieldBboxes
                    {
                        Page = new Bbox { Page = 1, X = 0.1f, Y = 0.1f, Width = 0.2f, Height = 0.1f },
                        DocumentDate = new Bbox { Page = 1, X = 0.2f, Y = 0.2f, Width = 0.2f, Height = 0.1f },
                        FilingDate = new Bbox { Page = 1, X = 0.3f, Y = 0.3f, Width = 0.2f, Height = 0.1f }
                    }
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Reception = "999",
                    Instrument = "LEASE",
                    Book = "98",
                    Page = "99",
                    DocumentDate = "2027-02-03",
                    FilingDate = "2027-02-04",
                    FieldBboxes = new FieldBboxes
                    {
                        Page = new Bbox { Page = 10, X = 0.4f, Y = 0.4f, Width = 0.2f, Height = 0.1f },
                        DocumentDate = new Bbox { Page = 10, X = 0.5f, Y = 0.5f, Width = 0.2f, Height = 0.1f },
                        FilingDate = new Bbox { Page = 10, X = 0.6f, Y = 0.6f, Width = 0.2f, Height = 0.1f }
                    }
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });
        var record = merged.Records?.Single();

        Assert.IsNotNull(record);
        Assert.AreEqual("DEED", record.Instrument);
        Assert.AreEqual("12", record.Book);
        Assert.AreEqual("34", record.Page);
        Assert.AreEqual("123", record.Reception);
        Assert.AreEqual("2026-01-01", record.DocumentDate);
        Assert.AreEqual("2026-01-02", record.FilingDate);
        Assert.AreEqual(1, record.FieldBboxes?.Page?.Page);
        Assert.AreEqual(1, record.FieldBboxes?.DocumentDate?.Page);
        Assert.AreEqual(1, record.FieldBboxes?.FilingDate?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenLaterBatchExtendsPreferredField_UsesLaterValueAndBbox()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Grantor = "Alice",
                    Reception = "123",
                    FieldBboxes = new FieldBboxes
                    {
                        Grantor = new Bbox { Page = 2, X = 0.1f, Y = 0.2f, Width = 0.3f, Height = 0.1f }
                    }
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Grantor = "Alice Smith",
                    Reception = "123456",
                    FieldBboxes = new FieldBboxes
                    {
                        Grantor = new Bbox { Page = 8, X = 0.4f, Y = 0.2f, Width = 0.3f, Height = 0.1f }
                    }
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });
        var record = merged.Records?.Single();

        Assert.IsNotNull(record);
        Assert.AreEqual("Alice Smith", record.Grantor);
        Assert.AreEqual("123456", record.Reception);
        Assert.AreEqual(8, record.FieldBboxes?.Grantor?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenLaterBatchExtendsReception_UsesLaterReceptionAndBbox()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Reception = "8174",
                    FieldBboxes = new FieldBboxes
                    {
                        Reception = new Bbox { Page = 1, X = 0.1f, Y = 0.2f, Width = 0.2f, Height = 0.1f }
                    }
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Reception = "817464",
                    FieldBboxes = new FieldBboxes
                    {
                        Reception = new Bbox { Page = 6, X = 0.4f, Y = 0.3f, Width = 0.2f, Height = 0.1f }
                    }
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });
        var record = merged.Records?.Single();

        Assert.IsNotNull(record);
        Assert.AreEqual("817464", record.Reception);
        Assert.AreEqual(6, record.FieldBboxes?.Reception?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenLaterBatchExtendsPreferredFieldWithoutBbox_RetainsEarlierBbox()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Grantor = "Alice",
                    FieldBboxes = new FieldBboxes
                    {
                        Grantor = new Bbox { Page = 3, X = 0.1f, Y = 0.2f, Width = 0.3f, Height = 0.1f }
                    }
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Grantor = "Alice Smith"
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });
        var record = merged.Records?.Single();

        Assert.IsNotNull(record);
        Assert.AreEqual("Alice Smith", record.Grantor);
        Assert.AreEqual(3, record.FieldBboxes?.Grantor?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenLaterBatchMatchesWinningValueAndAddsBbox_UsesThatBbox()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Instrument = "DEED",
                    Grantor = "Alice"
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Instrument = "DEED",
                    Grantor = "Alice",
                    FieldBboxes = new FieldBboxes
                    {
                        Grantor = new Bbox { Page = 8, X = 0.4f, Y = 0.2f, Width = 0.3f, Height = 0.1f }
                    }
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });

        Assert.AreEqual(1, merged.Records?.Count);
        Assert.AreEqual("Alice", merged.Records?.Single().Grantor);
        Assert.IsNotNull(merged.Records?.Single().FieldBboxes?.Grantor);
        Assert.AreEqual(8, merged.Records?.Single().FieldBboxes?.Grantor?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenLaterBatchMatchesWinningValueAndExistingBboxPresent_KeepsExistingBbox()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Grantor = "Alice",
                    FieldBboxes = new FieldBboxes
                    {
                        Grantor = new Bbox { Page = 4, X = 0.1f, Y = 0.2f, Width = 0.3f, Height = 0.1f }
                    }
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    Grantor = "Alice",
                    FieldBboxes = new FieldBboxes
                    {
                        Grantor = new Bbox { Page = 9, X = 0.4f, Y = 0.2f, Width = 0.3f, Height = 0.1f }
                    }
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });

        Assert.AreEqual(1, merged.Records?.Count);
        Assert.AreEqual("Alice", merged.Records?.Single().Grantor);
        Assert.AreEqual(4, merged.Records?.Single().FieldBboxes?.Grantor?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenExistingLegalDescriptionContainsLaterFragmentAndLacksBbox_BorrowsLaterBbox()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    LegalDescription = "LOT 1, BLOCK 2, SUNSET ESTATES"
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    LegalDescription = "LOT 1, BLOCK 2",
                    FieldBboxes = new FieldBboxes
                    {
                        LegalDescription = new Bbox { Page = 7, X = 0.5f, Y = 0.4f, Width = 0.3f, Height = 0.2f }
                    }
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });
        var record = merged.Records?.Single();

        Assert.IsNotNull(record);
        Assert.AreEqual("LOT 1, BLOCK 2, SUNSET ESTATES", record.LegalDescription);
        Assert.AreEqual(7, record.FieldBboxes?.LegalDescription?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenDescriptiveFieldsContinue_AppendsTextAndKeepsRepresentativeBbox()
    {
        var first = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    LegalDescription = "Block 58, Township 1",
                    Comments = "Subject to easement.",
                    FieldBboxes = new FieldBboxes
                    {
                        LegalDescription = new Bbox { Page = 2, X = 0.1f, Y = 0.3f, Width = 0.4f, Height = 0.2f }
                    }
                }
            ]
        };
        var second = new ParcelData
        {
            ParcelId = "P-1",
            Records =
            [
                new Record
                {
                    LegalDescription = "Block 59, Township 2",
                    Comments = "Excepting mineral rights.",
                    FieldBboxes = new FieldBboxes
                    {
                        LegalDescription = new Bbox { Page = 11, X = 0.5f, Y = 0.4f, Width = 0.3f, Height = 0.2f }
                    }
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });
        var record = merged.Records?.Single();

        Assert.IsNotNull(record);
        Assert.AreEqual($"Block 58, Township 1{Environment.NewLine}{Environment.NewLine}Block 59, Township 2", record.LegalDescription);
        Assert.AreEqual($"Subject to easement.{Environment.NewLine}{Environment.NewLine}Excepting mineral rights.", record.Comments);
        Assert.AreEqual(2, record.FieldBboxes?.LegalDescription?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenAllBatchesAreEmpty_ReturnsNoRecords()
    {
        var merged = InvokePrivateStatic<ParcelData>(
            nameof(TitleResearchWorker),
            "MergeBatchResults",
            new object[] { new List<ParcelData> { new() { ParcelId = "P-1", Records = [] }, new() { ParcelId = "P-1", Records = [] } } });

        Assert.IsNotNull(merged.Records);
        Assert.AreEqual(0, merged.Records.Count);
    }

    [TestMethod]
    public void OffsetBoundingBoxes_WhenBatchStartsAfterPageOne_OffsetsToDocumentPages()
    {
        var records = new List<Record>
        {
            new()
            {
                FieldBboxes = new FieldBboxes
                {
                    Instrument = new Bbox { Page = 1, X = 0.1f, Y = 0.1f, Width = 0.2f, Height = 0.2f },
                    Reception = new Bbox { Page = 2, X = 0.2f, Y = 0.2f, Width = 0.2f, Height = 0.1f }
                }
            }
        };

        InvokePrivateStatic<object?>(nameof(TitleResearchWorker), "OffsetBoundingBoxes", records, 9);

        Assert.AreEqual(10, records[0].FieldBboxes?.Instrument?.Page);
        Assert.AreEqual(11, records[0].FieldBboxes?.Reception?.Page);
    }

    [TestMethod]
    public void FormatStructuredLog_WhenFailureIsStructured_PreservesClassificationMetadata()
    {
        var log = TitleResearchFailureClassifier.FormatStructuredLog(
            TitleResearchFailureClassifier.Create(TitleResearchFailureCodes.OversizedImage, 3, "11-20", true),
            "detail");

        var parsed = TitleResearchFailureClassifier.ParseStructuredLog(log);

        Assert.IsNotNull(parsed);
        Assert.AreEqual(TitleResearchFailureCodes.OversizedImage, parsed.Code);
        Assert.AreEqual(3, parsed.Attempts);
        Assert.AreEqual("11-20", parsed.BatchRange);
        Assert.IsTrue(parsed.UsedCompaction);
    }

    private static T InvokePrivateStatic<T>(string typeName, string methodName, params object[] parameters)
    {
        var method = typeof(TitleResearchWorker).GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Static);

        Assert.IsNotNull(method, $"Unable to find private static method '{typeName}.{methodName}'.");

        var result = method.Invoke(null, parameters);
        return (T)result!;
    }

    private static byte[] CreatePngBytes(int width, int height)
    {
        using var image = new Image<Rgba32>(width, height);
        for (var x = 0; x < width; x++)
        {
            for (var y = 0; y < height; y++)
            {
                image[x, y] = new Rgba32((byte)(x % 255), (byte)(y % 255), (byte)((x + y) % 255));
            }
        }

        using var stream = new MemoryStream();
        image.SaveAsPng(stream);
        return stream.ToArray();
    }
}
