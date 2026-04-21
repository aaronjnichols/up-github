using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ICardsService
    {
        Task<List<DataDashboardCard>> GetAllCards(bool includeInactive = false);
        Task<DataDashboardCard?> GetCardById(int id, bool includeInactive = false);
        Task<List<DataDashboardCard>> GetCardsByDashboard(int dashboardId, bool includeInactive = false);
        Task<List<DataDashboardCard>> GetCardsBySection(int sectionId, bool includeInactive = false);
        Task<DataDashboardCard> CreateCard(CardViewModel card);
        Task<DataDashboardCard?> UpdateCard(CardViewModel card);
        Task<bool> SoftDeleteCard(int id);
        Task<DataDashboardCard?> DuplicateCard(int cardId);
    }
}
