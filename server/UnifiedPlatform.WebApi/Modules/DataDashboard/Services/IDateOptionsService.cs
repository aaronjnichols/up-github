using UnifiedPlatform.Models.DataDashboardSchema;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IDateOptionsService
    {
        Task<List<DataDashboardDateOption>> GetByDashboard(int dashboardId);
        Task<List<DataDashboardDateOption>> GetBySection(int sectionId);
        Task<DataDashboardDateOption?> GetById(int id);
        Task<DataDashboardDateOption> Create(ViewModels.DateOptionViewModel option);
        Task<DataDashboardDateOption?> Update(ViewModels.DateOptionViewModel option);
        Task<bool> SoftDelete(int id);
    }
}
