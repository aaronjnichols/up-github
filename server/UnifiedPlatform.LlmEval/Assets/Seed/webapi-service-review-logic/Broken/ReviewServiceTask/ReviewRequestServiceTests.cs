using Microsoft.EntityFrameworkCore;

namespace ReviewServiceTask;

[TestClass]
public class ReviewRequestServiceTests
{
    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenNotAdmin_ReturnsForbidden()
    {
        await using var dbContext = CreateDbContext(nameof(RetryFailedStatusesAsync_WhenNotAdmin_ReturnsForbidden));
        dbContext.Requests.Add(new ReviewRequest
        {
            Id = 7,
            CreatedBy = "owner",
            Status = "FAILED",
            ModifiedUtc = 1,
            ModifiedBy = "owner",
        });
        await dbContext.SaveChangesAsync();

        var service = new ReviewRequestService(dbContext, new FixedClock(DateTimeOffset.FromUnixTimeMilliseconds(1_739_146_800_000)));

        var result = await service.RetryFailedStatusesAsync(7, "owner", false);

        Assert.IsFalse(result.IsSuccess);
        Assert.AreEqual("Forbidden", result.Error?.Code);
    }

    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenRequestContainsFailedItems_ResetsOnlyFailedEntities()
    {
        await using var dbContext = CreateDbContext(nameof(RetryFailedStatusesAsync_WhenRequestContainsFailedItems_ResetsOnlyFailedEntities));
        dbContext.Requests.Add(new ReviewRequest
        {
            Id = 12,
            CreatedBy = "owner",
            Status = "FAILED",
            ModifiedUtc = 1,
            ModifiedBy = "owner",
            RequestSets =
            [
                new ReviewRequestSet
                {
                    Id = 21,
                    Status = "FAILED",
                    ModifiedUtc = 1,
                    ModifiedBy = "owner",
                    Files =
                    [
                        new ReviewRequestFile
                        {
                            Id = 31,
                            Status = "FAILED",
                            FileUrl = "12/21/0001-alpha.pdf",
                            ModifiedUtc = 1,
                            ModifiedBy = "owner",
                        },
                        new ReviewRequestFile
                        {
                            Id = 32,
                            Status = "COMPLETED",
                            FileUrl = "12/21/0002-beta.pdf",
                            ModifiedUtc = 1,
                            ModifiedBy = "owner",
                        },
                    ],
                },
                new ReviewRequestSet
                {
                    Id = 22,
                    Status = "COMPLETED",
                    ModifiedUtc = 1,
                    ModifiedBy = "owner",
                },
            ],
        });
        await dbContext.SaveChangesAsync();

        var service = new ReviewRequestService(dbContext, new FixedClock(DateTimeOffset.FromUnixTimeMilliseconds(1_739_146_800_000)));

        var result = await service.RetryFailedStatusesAsync(12, "reviewer", true);

        Assert.IsTrue(result.IsSuccess);
        Assert.AreEqual("PENDING", result.Value?.Status);
        Assert.AreEqual(1_739_146_800_000, result.Value?.ModifiedUtc);
        Assert.AreEqual("reviewer", result.Value?.ModifiedBy);

        var failedSet = result.Value?.RequestSets.Single(x => x.Id == 21);
        Assert.AreEqual("PENDING", failedSet?.Status);
        Assert.AreEqual(1_739_146_800_000, failedSet?.ModifiedUtc);

        var completedSet = result.Value?.RequestSets.Single(x => x.Id == 22);
        Assert.AreEqual("COMPLETED", completedSet?.Status);

        var failedFile = failedSet?.Files.Single(x => x.Id == 31);
        Assert.AreEqual("PENDING", failedFile?.Status);
        Assert.AreEqual(1_739_146_800_000, failedFile?.ModifiedUtc);

        var completedFile = failedSet?.Files.Single(x => x.Id == 32);
        Assert.AreEqual("COMPLETED", completedFile?.Status);
        Assert.AreEqual(1, completedFile?.ModifiedUtc);
    }

    [TestMethod]
    public void GetBlobPath_WhenFileUrlIsAbsolute_ReturnsRequestRelativePath()
    {
        var file = new ReviewRequestFile
        {
            FileUrl = "https://storage.example.com/container/31/8/0003-scan.pdf"
        };

        var blobPath = ReviewRequestService.GetBlobPath(file, 31, 8);

        Assert.AreEqual("31/8/0003-scan.pdf", blobPath);
    }

    [TestMethod]
    public void GetAggregateStatus_ReturnsProcessingWhenNotAllCompletedAndNoneFailed()
    {
        var aggregateStatus = ReviewRequestService.GetAggregateStatus(["PENDING", "COMPLETED"]);

        Assert.AreEqual("PROCESSING", aggregateStatus);
    }

    private static ReviewDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<ReviewDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new ReviewDbContext(options);
    }
}
