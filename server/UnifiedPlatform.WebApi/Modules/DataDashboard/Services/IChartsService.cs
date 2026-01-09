using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IChartsService
    {
        Task<List<DataDashboardChart>> GetAllCharts();
        Task<DataDashboardChart?> GetChartById(int id);
        Task<List<DataDashboardChart>> GetChartsByDashboard(int dashboardId);
        Task<List<DataDashboardChart>> GetChartsBySection(int sectionId);
        Task<DataDashboardChart> CreateChart(ChartViewModel chart);
        Task<DataDashboardChart?> UpdateChart(ChartViewModel chart);
        Task<bool> SoftDeleteChart(int id);
    }
}
