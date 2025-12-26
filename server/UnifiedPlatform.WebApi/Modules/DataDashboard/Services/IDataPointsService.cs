using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface IDataPointsService
    {
        Task<List<DataDashboardDataPoint>> GetAllDataPoints(string? applicationCode = null, DateOnly? startDate = null, DateOnly? endDate = null);
        Task<DataDashboardDataPoint?> GetDataPointById(int id);
        Task<DataDashboardDataPoint> CreateDataPoint(DataPointViewModel dataPoint);
        Task<DataDashboardDataPoint?> UpdateDataPoint(DataPointViewModel dataPoint);
        Task<bool> SoftDeleteDataPoint(int id);
    }
}
