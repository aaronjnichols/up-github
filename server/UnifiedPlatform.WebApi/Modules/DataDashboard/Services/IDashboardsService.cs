using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IDashboardsService
    {
        Task<List<DataDashboardDashboard>> GetAllDashboards(string? applicationCode = null);
        Task<DataDashboardDashboard?> GetDashboardById(int id);
        Task<DataDashboardDashboard> CreateDashboard(DashboardViewModel dashboard);
        Task<DataDashboardDashboard?> UpdateDashboard(DashboardViewModel dashboard);
        Task<bool> SoftDeleteDashboard(int id);
    }
}

