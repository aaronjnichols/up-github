using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ICardsService
    {
        Task<List<DataDashboardCard>> GetAllCards();
        Task<DataDashboardCard?> GetCardById(int id);
        Task<List<DataDashboardCard>> GetCardsByDashboard(int dashboardId);
        Task<List<DataDashboardCard>> GetCardsBySection(int sectionId);
        Task<DataDashboardCard> CreateCard(CardViewModel card);
        Task<DataDashboardCard?> UpdateCard(CardViewModel card);
        Task<bool> SoftDeleteCard(int id);
        Task<DataDashboardCard?> DuplicateCard(int cardId);
    }
}
