using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class ChartsService : IChartsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public ChartsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardChart>> GetAllCharts()
            => await _dbContext.DataDashboardCharts.Where(c => !c.IsDeleted).Include(c => c.Dashboard).Include(c => c.ChartType).ToListAsync();

        public async Task<DataDashboardChart?> GetChartById(int id)
            => await _dbContext.DataDashboardCharts.Include(c => c.Dashboard).Include(c => c.ChartType)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        public async Task<List<DataDashboardChart>> GetChartsByDashboard(int dashboardId)
            => await _dbContext.DataDashboardCharts.Where(c => c.DashboardId == dashboardId && !c.IsDeleted)
                .Include(c => c.ChartType).OrderBy(c => c.DisplayOrder).ToListAsync();

        public async Task<List<DataDashboardChart>> GetChartsBySection(int sectionId)
            => await _dbContext.DataDashboardCharts
                .Where(c => c.SectionId == sectionId && !c.IsDeleted)
                .Include(c => c.ChartType)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync();

        public async Task<DataDashboardChart> CreateChart(ChartViewModel chart)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardChart
            {
                DashboardId = chart.DashboardId,
                ChartTypeId = chart.ChartTypeId,
                SectionId = chart.SectionId,
                Title = chart.Title,
                Description = chart.Description,
                DisplayOrder = chart.DisplayOrder,
                RefreshIntervalSeconds = chart.RefreshIntervalSeconds,
                IsActive = chart.IsActive,
                ColumnSpan = chart.ColumnSpan > 0 ? chart.ColumnSpan : 1,
                ColumnOffset = chart.ColumnOffset,
                Content = chart.Content,
                ConfigurationJson = chart.ConfigurationJson,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardCharts.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardChart?> UpdateChart(ChartViewModel chart)
        {
            var entity = await _dbContext.DataDashboardCharts
                .FirstOrDefaultAsync(c => c.Id == chart.Id && !c.IsDeleted);

            if (entity == null) return null;

            entity.DashboardId = chart.DashboardId;
            entity.ChartTypeId = chart.ChartTypeId;
            entity.SectionId = chart.SectionId;
            entity.Title = chart.Title;
            entity.Description = chart.Description;
            entity.DisplayOrder = chart.DisplayOrder;
            entity.RefreshIntervalSeconds = chart.RefreshIntervalSeconds;
            entity.IsActive = chart.IsActive;
            entity.ColumnSpan = chart.ColumnSpan > 0 ? chart.ColumnSpan : entity.ColumnSpan;
            entity.ColumnOffset = chart.ColumnOffset;
            entity.Content = chart.Content;
            entity.ConfigurationJson = chart.ConfigurationJson;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteChart(int id)
        {
            var chart = await _dbContext.DataDashboardCharts.FindAsync(id);
            if (chart == null || chart.IsDeleted) return false;

            chart.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
