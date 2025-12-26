using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ICardTypesService
    {
        Task<List<DataDashboardCardType>> GetAllCardTypes();
        Task<DataDashboardCardType?> GetCardTypeById(int id);
        Task<DataDashboardCardType> CreateCardType(CardTypeViewModel cardType);
        Task<DataDashboardCardType?> UpdateCardType(CardTypeViewModel cardType);
        Task<bool> SoftDeleteCardType(int id);
    }
}
