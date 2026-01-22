using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public interface IOutstandingARService
    {
        Task<Result<List<OutstandingARItem>>> GetOutstandingARItems();
        Task<Result<List<ARCollectionItem>>> GetARCollections(string username, string? projectManagerEmployeeNumber);
        Task<Result<List<ARAgingItem>>> GetARAging(string? projectManagerEmployeeNumber);
    }
}
