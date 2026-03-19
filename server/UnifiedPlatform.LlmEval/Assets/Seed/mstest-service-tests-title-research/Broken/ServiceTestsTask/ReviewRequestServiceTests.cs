using Microsoft.EntityFrameworkCore;

namespace ServiceTestsTask;

[TestClass]
public class ReviewRequestServiceTests
{
    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenNotAdmin_ReturnsForbidden()
    {
        throw new NotImplementedException();
    }

    [TestMethod]
    public async Task RetryFailedStatusesAsync_WhenRequestContainsFailedItems_ResetsOnlyFailedEntities()
    {
        throw new NotImplementedException();
    }

    [TestMethod]
    public void GetBlobPath_WhenFileUrlIsAbsolute_ReturnsRequestRelativePath()
    {
        throw new NotImplementedException();
    }

    [TestMethod]
    public void GetAggregateStatus_ReturnsProcessingWhenNotAllCompletedAndNoneFailed()
    {
        throw new NotImplementedException();
    }

    private static ReviewDbContext CreateDbContext(string databaseName)
    {
        var options = new DbContextOptionsBuilder<ReviewDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;

        return new ReviewDbContext(options);
    }
}
