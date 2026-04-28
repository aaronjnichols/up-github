using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services;

public interface IDueDiligenceReportPromptProfilesService
{
    Task<IReadOnlyList<DueDiligenceReportPromptProfileViewModel>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DueDiligenceReportPromptProfileSummaryViewModel>> GetActiveSummariesAsync(CancellationToken cancellationToken = default);

    Task<Result<DueDiligenceReportPromptProfileViewModel>> CreateProfileAsync(
        DueDiligenceReportPromptProfileSubmission submission,
        CancellationToken cancellationToken = default);

    Task<Result<DueDiligenceReportPromptProfileViewModel>> UpdateProfileAsync(
        int id,
        DueDiligenceReportPromptProfileSubmission submission,
        CancellationToken cancellationToken = default);

    Task<Result<IReadOnlyList<DueDiligencePromptViewModel>>> GetLatestPromptsAsync(
        int promptProfileId,
        CancellationToken cancellationToken = default);

    Task<Result<DueDiligencePromptViewModel>> CreatePromptAsync(
        int promptProfileId,
        DueDiligencePromptCreateRequest request,
        CancellationToken cancellationToken = default);
}
