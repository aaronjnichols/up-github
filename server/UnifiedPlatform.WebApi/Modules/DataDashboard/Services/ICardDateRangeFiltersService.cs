using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ICardDateRangeFiltersService
    {
        Task<List<DataDashboardCardDateRangeFilter>> GetAllCardDateRangeFilters(string? applicationCode = null);
        Task<DataDashboardCardDateRangeFilter?> GetCardDateRangeFilterById(int id);
        Task<DataDashboardCardDateRangeFilter?> GetCardDateRangeFilterByCard(int cardId);
        Task<DataDashboardCardDateRangeFilter> CreateCardDateRangeFilter(CardDateRangeFilterViewModel filter);
        Task<DataDashboardCardDateRangeFilter?> UpdateCardDateRangeFilter(CardDateRangeFilterViewModel filter);
        Task<bool> SoftDeleteCardDateRangeFilter(int id);
    }
}
