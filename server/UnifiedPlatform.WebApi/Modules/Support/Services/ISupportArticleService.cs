using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.Support.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Support.Services;

public interface ISupportArticleService
{
    Task<Result<IEnumerable<SupportArticleListDto>>> GetPublishedAsync();
    Task<Result<IEnumerable<SupportArticleListDto>>> GetAllAsync();
    Task<Result<SupportArticleDetailDto>> GetBySlugAsync(string slug);
    Task<Result<SupportArticleDetailDto>> GetByIdAsync(int id);
    Task<Result<SupportArticleDetailDto>> CreateAsync(SupportArticleCreateRequest request);
    Task<Result<SupportArticleDetailDto>> UpdateAsync(int id, SupportArticleUpdateRequest request);
    Task<Result> DeleteAsync(int id);
}
