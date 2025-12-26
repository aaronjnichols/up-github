using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IChartMetricsService
    {
        Task<List<DataDashboardChartMetric>> GetAllChartMetrics();
        Task<DataDashboardChartMetric?> GetChartMetricById(int id);
        Task<List<DataDashboardChartMetric>> GetChartMetricsByChart(int chartId);
        Task<DataDashboardChartMetric> CreateChartMetric(ChartMetricViewModel chartMetric);
        Task<DataDashboardChartMetric?> UpdateChartMetric(ChartMetricViewModel chartMetric);
        Task<bool> SoftDeleteChartMetric(int id);
    }
}
