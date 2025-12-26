using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class ChartDateRangeFiltersService : IChartDateRangeFiltersService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public ChartDateRangeFiltersService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardChartDateRangeFilter>> GetAllChartDateRangeFilters()
            => await _dbContext.DataDashboardChartDateRangeFilters.Where(f => !f.IsDeleted).ToListAsync();

        public async Task<DataDashboardChartDateRangeFilter?> GetChartDateRangeFilterById(int id)
            => await _dbContext.DataDashboardChartDateRangeFilters.FirstOrDefaultAsync(f => f.Id == id && !f.IsDeleted);

        public async Task<DataDashboardChartDateRangeFilter?> GetChartDateRangeFilterByChart(int chartId)
            => await _dbContext.DataDashboardChartDateRangeFilters.FirstOrDefaultAsync(f => f.ChartId == chartId && !f.IsDeleted);

        public async Task<DataDashboardChartDateRangeFilter> CreateChartDateRangeFilter(ChartDateRangeFilterViewModel filter)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardChartDateRangeFilter
            {
                ChartId = filter.ChartId,
                StartDateUtc = filter.StartDateUtc,
                EndDateUtc = filter.EndDateUtc,
                UseRelativeRange = filter.UseRelativeRange,
                RelativeDays = filter.RelativeDays,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardChartDateRangeFilters.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardChartDateRangeFilter?> UpdateChartDateRangeFilter(ChartDateRangeFilterViewModel filter)
        {
            var entity = await _dbContext.DataDashboardChartDateRangeFilters
                .FirstOrDefaultAsync(f => f.Id == filter.Id && !f.IsDeleted);

            if (entity == null) return null;

            entity.ChartId = filter.ChartId;
            entity.StartDateUtc = filter.StartDateUtc;
            entity.EndDateUtc = filter.EndDateUtc;
            entity.UseRelativeRange = filter.UseRelativeRange;
            entity.RelativeDays = filter.RelativeDays;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteChartDateRangeFilter(int id)
        {
            var filter = await _dbContext.DataDashboardChartDateRangeFilters.FindAsync(id);
            if (filter == null || filter.IsDeleted) return false;

            filter.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
