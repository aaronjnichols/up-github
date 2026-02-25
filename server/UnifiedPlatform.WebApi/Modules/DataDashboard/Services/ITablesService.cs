using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ITablesService
    {
        Task<List<DataDashboardTable>> GetAllTables();
        Task<DataDashboardTable?> GetTableById(int id);
        Task<List<DataDashboardTable>> GetTablesByDashboard(int dashboardId);
        Task<List<DataDashboardTable>> GetTablesBySection(int sectionId);
        Task<DataDashboardTable> CreateTable(TableBindingModel table);
        Task<DataDashboardTable?> UpdateTable(TableBindingModel table);
        Task<bool> SoftDeleteTable(int id);
        Task<DataDashboardTable?> DuplicateTable(int tableId);
    }
}
