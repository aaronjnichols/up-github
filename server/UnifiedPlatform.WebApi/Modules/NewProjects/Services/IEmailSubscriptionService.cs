using UnifiedPlatform.WebApi.Modules.NewProjects.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.NewProjects.Services
{
    public interface IEmailSubscriptionService
    {
        Task<List<EmailSubscriptionViewModel>> GetUserSubscriptionsAsync(string username);

        Task<EmailSubscriptionViewModel?> GetByIdAsync(int id, string username);

        Task<EmailSubscriptionViewModel> CreateAsync(CreateEmailSubscriptionRequest request, string username);

        Task<EmailSubscriptionViewModel> UpdateAsync(int id, UpdateEmailSubscriptionRequest request, string username);

        Task DeleteAsync(int id, string username);

        Task<EmailSubscriptionViewModel> ToggleActiveAsync(int id, string username);
    }
}
