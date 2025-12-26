using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IValueTypesService
    {
        Task<List<DataDashboardValueType>> GetAllValueTypes();
        Task<DataDashboardValueType?> GetValueTypeById(int id);
        Task<DataDashboardValueType> CreateValueType(ValueTypeViewModel valueType);
        Task<DataDashboardValueType?> UpdateValueType(ValueTypeViewModel valueType);
        Task<bool> SoftDeleteValueType(int id);
    }
}

