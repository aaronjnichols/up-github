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
    public void MergeBatchResults_WhenOverlapOmitsBoundaryKeyField_MergesPartialKeyDuplicates()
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
                    Reception = "123",
                    Instrument = "DEED",
                    Book = "12",
                    Page = "34",
                    DocumentDate = "2026-01-01",
                    Grantor = "Alice",
                    Grantee = "Bob",
                    Comments = "Merged record"
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });

        Assert.AreEqual(1, merged.Records?.Count);
        Assert.AreEqual("2026-01-01", merged.Records?.Single().DocumentDate);
        Assert.AreEqual("Alice", merged.Records?.Single().Grantor);
        Assert.AreEqual("Bob", merged.Records?.Single().Grantee);
        Assert.AreEqual("Merged record", merged.Records?.Single().Comments);
    }

    [TestMethod]
    public void MergeBatchResults_WhenDuplicateRecordsHaveComplementaryFieldsAndBboxes_MergesFieldByField()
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
                    Grantor = "Alice",
                    FieldBboxes = new FieldBboxes
                    {
                        Grantor = new Bbox { Page = 10, X = 0.1f, Y = 0.1f, Width = 0.2f, Height = 0.1f }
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
                    Reception = "123",
                    Instrument = "DEED",
                    Book = "12",
                    Page = "34",
                    DocumentDate = "2026-01-01",
                    Grantee = "Bob",
                    Comments = "Corrective deed",
                    FieldBboxes = new FieldBboxes
                    {
                        Grantee = new Bbox { Page = 10, X = 0.4f, Y = 0.1f, Width = 0.2f, Height = 0.1f }
                    }
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });
        var record = merged.Records?.Single();

        Assert.IsNotNull(record);
        Assert.AreEqual("Alice", record.Grantor);
        Assert.AreEqual("Bob", record.Grantee);
        Assert.AreEqual("Corrective deed", record.Comments);
        Assert.IsNotNull(record.FieldBboxes?.Grantor);
        Assert.IsNotNull(record.FieldBboxes?.Grantee);
        Assert.AreEqual(10, record.FieldBboxes?.Grantor?.Page);
        Assert.AreEqual(10, record.FieldBboxes?.Grantee?.Page);
    }

    [TestMethod]
    public void MergeBatchResults_WhenStrongIdentifiersConflict_DoesNotMergeRecords()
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
                    Page = "34"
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
                    Instrument = "DEED",
                    Book = "12",
                    Page = "34"
                }
            ]
        };

        var merged = InvokePrivateStatic<ParcelData>(nameof(TitleResearchWorker), "MergeBatchResults", new object[] { new List<ParcelData> { first, second } });

        Assert.AreEqual(2, merged.Records?.Count);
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
                    Instrument = new Bbox { Page = 1, X = 0.1f, Y = 0.1f, Width = 0.2f, Height = 0.2f }
                }
            }
        };

        InvokePrivateStatic<object?>(nameof(TitleResearchWorker), "OffsetBoundingBoxes", records, 9);

        Assert.AreEqual(10, records[0].FieldBboxes?.Instrument?.Page);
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
