using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

public interface ITitleResearchPromptsService
{
    Task<IReadOnlyList<TitleResearchPromptViewModel>> GetLatestByTypeAsync(CancellationToken cancellationToken = default);
    Task<Result<TitleResearchPromptViewModel>> CreateAsync(TitleResearchPromptCreateRequest request, CancellationToken cancellationToken = default);
}
