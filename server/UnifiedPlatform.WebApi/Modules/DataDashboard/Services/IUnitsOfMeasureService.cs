using UnifiedPlatform.Models.DataDashboardSchema;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IUnitsOfMeasureService
    {
        Task<List<DataDashboardUnitsOfMeasure>> GetAllUnitsOfMeasure();
        Task<DataDashboardUnitsOfMeasure?> GetUnitsOfMeasureById(int id);
        Task<DataDashboardUnitsOfMeasure> CreateUnitsOfMeasure(ViewModels.UnitsOfMeasureViewModel unitsOfMeasure);
        Task<DataDashboardUnitsOfMeasure?> UpdateUnitsOfMeasure(ViewModels.UnitsOfMeasureViewModel unitsOfMeasure);
        Task<bool> SoftDeleteUnitsOfMeasure(int id);
    }
}
