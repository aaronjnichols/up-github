using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

public interface ITitleResearchRequestsService
{
    Task<Result<TitleResearchRequestViewModel>> CreateAsync(
        TitleResearchRequestSubmission submission,
        IReadOnlyDictionary<string, IFormFile> uploadedFiles,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TitleResearchRequestSummaryViewModel>> GetVisibleSummariesAsync(
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchRequestViewModel>> GetVisibleByIdAsync(
        int requestId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchRequestViewModel>> RetryFailedStatusesAsync(
        int requestId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchRequestViewModel>> RetryFailedFileAsync(
        int requestId,
        int requestSetId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchFileDownload>> GetDownloadAsync(
        int requestId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchFileDownload>> GetRequestRunbookAsync(
        int requestId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchFileDownload>> GetSetRunbookAsync(
        int requestId,
        int requestSetId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchFileReviewViewModel>> GetFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchFileReviewViewModel>> SaveFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        TitleResearchFileReviewUpdateRequest request,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    Task<Result<TitleResearchFileReviewViewModel>> CompleteFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    string GetContainerName();
}
