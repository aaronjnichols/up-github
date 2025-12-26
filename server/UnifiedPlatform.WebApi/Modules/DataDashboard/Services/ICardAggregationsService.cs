using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ICardAggregationsService
    {
        Task<List<DataDashboardCardAggregation>> GetAllCardAggregations(string? applicationCode = null);
        Task<DataDashboardCardAggregation?> GetCardAggregationById(int id);
        Task<DataDashboardCardAggregation?> GetCardAggregationByCard(int cardId);
        Task<DataDashboardCardAggregation> CreateCardAggregation(CardAggregationViewModel aggregation);
        Task<DataDashboardCardAggregation?> UpdateCardAggregation(CardAggregationViewModel aggregation);
        Task<bool> SoftDeleteCardAggregation(int id);
    }
}
