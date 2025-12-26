using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IMetricsService
    {
        Task<List<DataDashboardMetric>> GetAllMetrics(string? applicationCode = null);
        Task<DataDashboardMetric?> GetMetricById(int id);
        Task<DataDashboardMetric> CreateMetric(MetricViewModel metric);
        Task<DataDashboardMetric?> UpdateMetric(MetricViewModel metric);
        Task<bool> SoftDeleteMetric(int id);
    }
}
