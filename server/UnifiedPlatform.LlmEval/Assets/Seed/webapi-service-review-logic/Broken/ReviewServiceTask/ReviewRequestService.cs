using Microsoft.EntityFrameworkCore;

namespace ReviewServiceTask;

public sealed class ReviewRequestService(ReviewDbContext dbContext, IClock clock)
{
    private const string PendingStatus = "PENDING";
    private const string FailedStatus = "FAILED";
    private const string CompletedStatus = "COMPLETED";
    private const string ProcessingStatus = "PROCESSING";

    public async Task<Result<ReviewRequest>> RetryFailedStatusesAsync(int requestId, string username, bool isAdmin)
    {
        var request = await dbContext.Requests
            .Include(x => x.RequestSets)
            .ThenInclude(x => x.Files)
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);

        if (request is null)
        {
            return Result<ReviewRequest>.Failure(Error.NotFound("Request not found."));
        }

        if (!isAdmin)
        {
            return Result<ReviewRequest>.Success(request);
        }

        var now = clock.UtcNow.ToUnixTimeSeconds();

        foreach (var requestSet in request.RequestSets.Where(x => !x.IsDeleted))
        {
            requestSet.Status = PendingStatus;
            requestSet.ModifiedUtc = now;
            requestSet.ModifiedBy = username;

            foreach (var file in requestSet.Files.Where(x => !x.IsDeleted))
            {
                file.Status = PendingStatus;
                file.ModifiedUtc = now;
                file.ModifiedBy = username;
            }
        }

        request.Status = PendingStatus;
        request.ModifiedUtc = now;
        request.ModifiedBy = username;

        await dbContext.SaveChangesAsync();

        return Result<ReviewRequest>.Success(request);
    }

    public static string GetBlobPath(ReviewRequestFile file, int requestId, int requestSetId)
    {
        if (Uri.TryCreate(file.FileUrl, UriKind.Absolute, out var absoluteUri))
        {
            return absoluteUri.AbsolutePath.TrimStart('/');
        }

        return file.FileUrl.TrimStart('/');
    }

    public static string GetAggregateStatus(IEnumerable<string> statuses)
    {
        var allStatuses = statuses.ToList();
        if (allStatuses.Count == 0)
        {
            return ProcessingStatus;
        }

        if (allStatuses.Any(status => string.Equals(status, CompletedStatus, StringComparison.OrdinalIgnoreCase)))
        {
            return CompletedStatus;
        }

        if (allStatuses.Any(status => string.Equals(status, FailedStatus, StringComparison.OrdinalIgnoreCase)))
        {
            return FailedStatus;
        }

        return ProcessingStatus;
    }
}
