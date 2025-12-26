using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class ChartAggregationsService : IChartAggregationsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public ChartAggregationsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardChartAggregation>> GetAllChartAggregations(string? applicationCode = null)
        {
            IQueryable<DataDashboardChartAggregation> query = _dbContext.DataDashboardChartAggregations
                .Where(a => !a.IsDeleted)
                .Include(a => a.Chart)
                .ThenInclude(c => c.Dashboard);

            if (!string.IsNullOrEmpty(applicationCode))
            {
                query = query.Where(a => a.Chart.Dashboard.ApplicationCode == applicationCode);
            }

            return await query.ToListAsync();
        }

        public async Task<DataDashboardChartAggregation?> GetChartAggregationById(int id)
            => await _dbContext.DataDashboardChartAggregations.FirstOrDefaultAsync(a => a.Id == id && !a.IsDeleted);

        public async Task<DataDashboardChartAggregation?> GetChartAggregationByChart(int chartId)
            => await _dbContext.DataDashboardChartAggregations.FirstOrDefaultAsync(a => a.ChartId == chartId && !a.IsDeleted);

        public async Task<DataDashboardChartAggregation> CreateChartAggregation(ChartAggregationViewModel aggregation)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardChartAggregation
            {
                ChartId = aggregation.ChartId,
                AggregationType = aggregation.AggregationType,
                GroupByInterval = aggregation.GroupByInterval,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardChartAggregations.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardChartAggregation?> UpdateChartAggregation(ChartAggregationViewModel aggregation)
        {
            var entity = await _dbContext.DataDashboardChartAggregations
                .FirstOrDefaultAsync(a => a.Id == aggregation.Id && !a.IsDeleted);

            if (entity == null) return null;

            entity.ChartId = aggregation.ChartId;
            entity.AggregationType = aggregation.AggregationType;
            entity.GroupByInterval = aggregation.GroupByInterval;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteChartAggregation(int id)
        {
            var aggregation = await _dbContext.DataDashboardChartAggregations.FindAsync(id);
            if (aggregation == null || aggregation.IsDeleted) return false;

            aggregation.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
