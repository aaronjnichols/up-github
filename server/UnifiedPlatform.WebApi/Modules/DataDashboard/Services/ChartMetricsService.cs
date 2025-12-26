using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class ChartMetricsService : IChartMetricsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public ChartMetricsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardChartMetric>> GetAllChartMetrics()
            => await _dbContext.DataDashboardChartMetrics.Where(cm => !cm.IsDeleted).Include(cm => cm.Metric).ToListAsync();

        public async Task<DataDashboardChartMetric?> GetChartMetricById(int id)
            => await _dbContext.DataDashboardChartMetrics.Include(cm => cm.Metric)
                .FirstOrDefaultAsync(cm => cm.Id == id && !cm.IsDeleted);

        public async Task<List<DataDashboardChartMetric>> GetChartMetricsByChart(int chartId)
            => await _dbContext.DataDashboardChartMetrics.Where(cm => cm.ChartId == chartId && !cm.IsDeleted)
                .Include(cm => cm.Metric).OrderBy(cm => cm.DisplayOrder).ToListAsync();

        public async Task<DataDashboardChartMetric> CreateChartMetric(ChartMetricViewModel chartMetric)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardChartMetric
            {
                ChartId = chartMetric.ChartId,
                MetricId = chartMetric.MetricId,
                DisplayOrder = chartMetric.DisplayOrder,
                IsVisibleByDefault = chartMetric.IsVisibleByDefault,
                Color = chartMetric.Color,
                ChartType = chartMetric.ChartType,
                YAxisId = chartMetric.YAxisId,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardChartMetrics.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardChartMetric?> UpdateChartMetric(ChartMetricViewModel chartMetric)
        {
            var entity = await _dbContext.DataDashboardChartMetrics
                .FirstOrDefaultAsync(cm => cm.Id == chartMetric.Id && !cm.IsDeleted);

            if (entity == null) return null;

            entity.ChartId = chartMetric.ChartId;
            entity.MetricId = chartMetric.MetricId;
            entity.DisplayOrder = chartMetric.DisplayOrder;
            entity.IsVisibleByDefault = chartMetric.IsVisibleByDefault;
            entity.Color = chartMetric.Color;
            entity.ChartType = chartMetric.ChartType;
            entity.YAxisId = chartMetric.YAxisId;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteChartMetric(int id)
        {
            var chartMetric = await _dbContext.DataDashboardChartMetrics.FindAsync(id);
            if (chartMetric == null || chartMetric.IsDeleted) return false;

            chartMetric.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
