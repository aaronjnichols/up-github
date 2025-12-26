using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IChartDateRangeFiltersService
    {
        Task<List<DataDashboardChartDateRangeFilter>> GetAllChartDateRangeFilters();
        Task<DataDashboardChartDateRangeFilter?> GetChartDateRangeFilterById(int id);
        Task<DataDashboardChartDateRangeFilter?> GetChartDateRangeFilterByChart(int chartId);
        Task<DataDashboardChartDateRangeFilter> CreateChartDateRangeFilter(ChartDateRangeFilterViewModel filter);
        Task<DataDashboardChartDateRangeFilter?> UpdateChartDateRangeFilter(ChartDateRangeFilterViewModel filter);
        Task<bool> SoftDeleteChartDateRangeFilter(int id);
    }
}
