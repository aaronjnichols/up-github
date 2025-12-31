
namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Services
{
    public interface IOutstandingARService
    {
        Task<List<OutstandingARItem>> GetOutstandingARItems();
    }
}
