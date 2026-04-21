using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ITablesService
    {
        Task<List<DataDashboardTable>> GetAllTables(bool includeInactive = false);
        Task<DataDashboardTable?> GetTableById(int id, bool includeInactive = false);
        Task<List<DataDashboardTable>> GetTablesByDashboard(int dashboardId, bool includeInactive = false);
        Task<List<DataDashboardTable>> GetTablesBySection(int sectionId, bool includeInactive = false);
        Task<DataDashboardTable> CreateTable(TableBindingModel table);
        Task<DataDashboardTable?> UpdateTable(TableBindingModel table);
        Task<bool> SoftDeleteTable(int id);
        Task<DataDashboardTable?> DuplicateTable(int tableId);
    }
}
