using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ISectionsService
    {
        Task<List<DataDashboardSection>> GetAllSections();
        Task<DataDashboardSection?> GetSectionById(int id);
        Task<List<DataDashboardSection>> GetSectionsByDashboard(int dashboardId);
        Task<DataDashboardSection> CreateSection(SectionViewModel section);
        Task<DataDashboardSection?> UpdateSection(SectionViewModel section);
        Task<bool> SoftDeleteSection(int id);
    }
}
