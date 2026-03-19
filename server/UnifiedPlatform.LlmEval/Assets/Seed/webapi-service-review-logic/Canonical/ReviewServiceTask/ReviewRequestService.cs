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
        if (!isAdmin)
        {
            return Result<ReviewRequest>.Failure(Error.Forbidden("Only admins can retry failed requests."));
        }

        var request = await dbContext.Requests
            .Include(x => x.RequestSets)
            .ThenInclude(x => x.Files)
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted);

        if (request is null)
        {
            return Result<ReviewRequest>.Failure(Error.NotFound("Request not found."));
        }

        var now = clock.UtcNow.ToUnixTimeMilliseconds();

        foreach (var requestSet in request.RequestSets.Where(x => !x.IsDeleted))
        {
            foreach (var file in requestSet.Files.Where(x => !x.IsDeleted))
            {
                if (!string.Equals(file.Status, FailedStatus, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                file.Status = PendingStatus;
                file.ModifiedUtc = now;
                file.ModifiedBy = username;
            }

            if (!string.Equals(requestSet.Status, FailedStatus, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            requestSet.Status = PendingStatus;
            requestSet.ModifiedUtc = now;
            requestSet.ModifiedBy = username;
        }

        if (string.Equals(request.Status, FailedStatus, StringComparison.OrdinalIgnoreCase))
        {
            request.Status = PendingStatus;
            request.ModifiedUtc = now;
            request.ModifiedBy = username;
        }

        await dbContext.SaveChangesAsync();

        return Result<ReviewRequest>.Success(request);
    }

    public static string GetBlobPath(ReviewRequestFile file, int requestId, int requestSetId)
    {
        if (Uri.TryCreate(file.FileUrl, UriKind.Absolute, out var absoluteUri))
        {
            return $"{requestId}/{requestSetId}/{absoluteUri.Segments.Last().TrimEnd('/')}";
        }

        return file.FileUrl.TrimStart('/');
    }

    public static string GetAggregateStatus(IEnumerable<string> statuses)
    {
        var allStatuses = statuses.ToList();
        if (allStatuses.Count == 0)
        {
            return FailedStatus;
        }

        if (allStatuses.Any(status => string.Equals(status, FailedStatus, StringComparison.OrdinalIgnoreCase)))
        {
            return FailedStatus;
        }

        return allStatuses.All(status => string.Equals(status, CompletedStatus, StringComparison.OrdinalIgnoreCase))
            ? CompletedStatus
            : ProcessingStatus;
    }
}
