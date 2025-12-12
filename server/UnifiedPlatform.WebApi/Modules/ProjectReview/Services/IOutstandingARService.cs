
namespace UnifiedPlatform.WebApi.ProjectReview.Services
{
    public interface IOutstandingARService
    {
        Task<List<OutstandingARItem>> GetOutstandingARItems();
    }
}
