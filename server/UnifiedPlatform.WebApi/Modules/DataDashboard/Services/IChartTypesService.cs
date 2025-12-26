using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IChartTypesService
    {
        Task<List<DataDashboardChartType>> GetAllChartTypes();
        Task<DataDashboardChartType?> GetChartTypeById(int id);
        Task<DataDashboardChartType> CreateChartType(ChartTypeViewModel chartType);
        Task<DataDashboardChartType?> UpdateChartType(ChartTypeViewModel chartType);
        Task<bool> SoftDeleteChartType(int id);
    }
}
