using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IChartAggregationsService
    {
        Task<List<DataDashboardChartAggregation>> GetAllChartAggregations(string? applicationCode = null);
        Task<DataDashboardChartAggregation?> GetChartAggregationById(int id);
        Task<DataDashboardChartAggregation?> GetChartAggregationByChart(int chartId);
        Task<DataDashboardChartAggregation> CreateChartAggregation(ChartAggregationViewModel aggregation);
        Task<DataDashboardChartAggregation?> UpdateChartAggregation(ChartAggregationViewModel aggregation);
        Task<bool> SoftDeleteChartAggregation(int id);
    }
}
