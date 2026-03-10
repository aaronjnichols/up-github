using Microsoft.AspNetCore.Http;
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

    Task<Result<TitleResearchFileDownload>> GetDownloadAsync(
        int requestId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default);

    string GetContainerName();
}
