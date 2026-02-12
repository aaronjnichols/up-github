using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class MetricsService : IMetricsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public MetricsService(
            UnifiedPlatformDataContext dbContext,
            ICurrentUserService currentUserService
        )
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardMetric>> GetAllMetrics(string? applicationCode = null)
        {
            IQueryable<DataDashboardMetric> query = _dbContext.DataDashboardMetrics
                .Where(m => !m.IsDeleted)
                .Include(m => m.Category)
                .Include(m => m.UnitOfMeasure);

            if (!string.IsNullOrEmpty(applicationCode))
            {
                query = query.Where(m => m.Category.ApplicationCode == applicationCode);
            }

            return await query.ToListAsync();
        }

        public async Task<DataDashboardMetric?> GetMetricById(int id)
        {
            return await _dbContext.DataDashboardMetrics
                .Include(m => m.Category)
                .Include(m => m.UnitOfMeasure)
                .FirstOrDefaultAsync(m => m.Id == id && !m.IsDeleted);
        }

        public async Task<DataDashboardMetric> CreateMetric(MetricViewModel metric)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardMetric
            {
                CategoryId = metric.CategoryId,
                Name = metric.Name,
                DataType = metric.DataType,
                UnitOfMeasureId = metric.UnitOfMeasureId,
            };

            _dbContext.DataDashboardMetrics.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardMetric?> UpdateMetric(MetricViewModel metric)
        {
            var entity = await _dbContext.DataDashboardMetrics
                .FirstOrDefaultAsync(m => m.Id == metric.Id && !m.IsDeleted);

            if (entity == null)
                return null;

            entity.CategoryId = metric.CategoryId;
            entity.Name = metric.Name;
            entity.DataType = metric.DataType;
            entity.UnitOfMeasureId = metric.UnitOfMeasureId;

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteMetric(int id)
        {
            var metric = await _dbContext.DataDashboardMetrics.FindAsync(id);
            if (metric == null || metric.IsDeleted)
            {
                return false;
            }

            metric.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
