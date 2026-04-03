using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IChartsService
    {
        Task<List<DataDashboardChart>> GetAllCharts(bool includeInactive = false);
        Task<DataDashboardChart?> GetChartById(int id, bool includeInactive = false);
        Task<List<DataDashboardChart>> GetChartsByDashboard(int dashboardId, bool includeInactive = false);
        Task<List<DataDashboardChart>> GetChartsBySection(int sectionId, bool includeInactive = false);
        Task<DataDashboardChart> CreateChart(ChartViewModel chart);
        Task<DataDashboardChart?> UpdateChart(ChartViewModel chart);
        Task<bool> SoftDeleteChart(int id);
    }
}
