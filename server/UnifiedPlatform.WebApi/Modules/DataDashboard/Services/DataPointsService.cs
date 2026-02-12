using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class DataPointsService : IDataPointsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public DataPointsService(
            UnifiedPlatformDataContext dbContext
        )
        {
            _dbContext = dbContext;
        }

        public async Task<List<DataDashboardDataPoint>> GetAllDataPoints(string? applicationCode = null, DateOnly? startDate = null, DateOnly? endDate = null)
        {
            IQueryable<DataDashboardDataPoint> query = _dbContext.DataDashboardDataPoints
                .Where(dp => !dp.IsDeleted)
                .Include(dp => dp.Metric)
                .ThenInclude(m => m.Category)
                .Include(dp => dp.ValueType);

            if (startDate.HasValue && endDate.HasValue)
            {
                var startDateTime = new DateTimeOffset(startDate.Value.ToDateTime(new TimeOnly(0, 0), DateTimeKind.Utc)).ToUnixTimeMilliseconds();
                var endDateTime = new DateTimeOffset(endDate.Value.ToDateTime(new TimeOnly(23, 59, 59), DateTimeKind.Utc)).ToUnixTimeMilliseconds();
                query = query.Where(dp => dp.EntryDateUtc >= startDateTime && dp.EntryDateUtc <= endDateTime);
            }

            if (!string.IsNullOrEmpty(applicationCode))
            {
                query = query.Where(dp => dp.Metric.Category.ApplicationCode == applicationCode);
            }

            return await query.ToListAsync();
        }

        public async Task<DataDashboardDataPoint?> GetDataPointById(int id)
        {
            return await _dbContext.DataDashboardDataPoints
                .Include(dp => dp.Metric)
                .Include(dp => dp.ValueType)
                .FirstOrDefaultAsync(dp => dp.Id == id && !dp.IsDeleted);
        }

        public async Task<DataDashboardDataPoint> CreateDataPoint(DataPointViewModel dataPoint)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var entity = new DataDashboardDataPoint
            {
                MetricId = dataPoint.MetricId,
                ValueTypeId = dataPoint.ValueTypeId,
                NumericValue = dataPoint.NumericValue,
                TextValue = dataPoint.TextValue,
                EntryDateUtc = dataPoint.EntryDateUtc,
            };

            _dbContext.DataDashboardDataPoints.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardDataPoint?> UpdateDataPoint(DataPointViewModel dataPoint)
        {
            var entity = await _dbContext.DataDashboardDataPoints
                .FirstOrDefaultAsync(dp => dp.Id == dataPoint.Id && !dp.IsDeleted);

            if (entity == null)
                return null;

            entity.MetricId = dataPoint.MetricId;
            entity.ValueTypeId = dataPoint.ValueTypeId;
            entity.NumericValue = dataPoint.NumericValue;
            entity.TextValue = dataPoint.TextValue;
            entity.EntryDateUtc = dataPoint.EntryDateUtc;

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteDataPoint(int id)
        {
            var dataPoint = await _dbContext.DataDashboardDataPoints.FindAsync(id);
            if (dataPoint == null || dataPoint.IsDeleted)
            {
                return false;
            }

            dataPoint.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
