using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class ChartsService : IChartsService
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ChartsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService, IHttpContextAccessor httpContextAccessor)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<DataDashboardChart>> GetAllCharts()
        {
            var charts = await _dbContext.DataDashboardCharts.Where(c => !c.IsDeleted).Include(c => c.Dashboard).Include(c => c.ChartType).ToListAsync();

            if (IsAdmin())
            {
                return charts;
            }

            var publicDashboardIds = await _dbContext.DataDashboardDashboards
                .Where(d => !d.IsDeleted && d.IsPublic)
                .Select(d => d.Id)
                .ToHashSetAsync();

            var activeSectionIds = await _dbContext.DataDashboardSections
                .Where(s => !s.IsDeleted && s.IsActive && publicDashboardIds.Contains(s.DashboardId))
                .Select(s => s.Id)
                .ToHashSetAsync();

            return charts
                .Where(c => c.IsActive
                    && publicDashboardIds.Contains(c.DashboardId)
                    && (c.SectionId == null || activeSectionIds.Contains(c.SectionId.Value)))
                .ToList();
        }

        public async Task<DataDashboardChart?> GetChartById(int id)
        {
            var chart = await _dbContext.DataDashboardCharts.Include(c => c.Dashboard).Include(c => c.ChartType)
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (chart == null || IsAdmin())
            {
                return chart;
            }

            if (!chart.IsActive)
            {
                return null;
            }

            var isPublicDashboard = await _dbContext.DataDashboardDashboards
                .AnyAsync(d => d.Id == chart.DashboardId && !d.IsDeleted && d.IsPublic);

            if (!isPublicDashboard)
            {
                return null;
            }

            if (chart.SectionId != null)
            {
                var hasActiveSection = await _dbContext.DataDashboardSections.AnyAsync(s =>
                    s.Id == chart.SectionId.Value
                    && s.DashboardId == chart.DashboardId
                    && !s.IsDeleted
                    && s.IsActive);

                if (!hasActiveSection)
                {
                    return null;
                }
            }

            return chart;
        }

        public async Task<List<DataDashboardChart>> GetChartsByDashboard(int dashboardId)
        {
            if (!IsAdmin())
            {
                var isPublicDashboard = await _dbContext.DataDashboardDashboards
                    .AnyAsync(d => d.Id == dashboardId && !d.IsDeleted && d.IsPublic);
                if (!isPublicDashboard)
                {
                    return [];
                }
            }

            var charts = await _dbContext.DataDashboardCharts.Where(c => c.DashboardId == dashboardId && !c.IsDeleted)
                .Include(c => c.ChartType).OrderBy(c => c.DisplayOrder).ToListAsync();

            if (IsAdmin())
            {
                return charts;
            }

            var activeSectionIds = await _dbContext.DataDashboardSections
                .Where(s => s.DashboardId == dashboardId && !s.IsDeleted && s.IsActive)
                .Select(s => s.Id)
                .ToHashSetAsync();

            return charts
                .Where(c => c.IsActive
                    && (c.SectionId == null || activeSectionIds.Contains(c.SectionId.Value)))
                .ToList();
        }

        public async Task<List<DataDashboardChart>> GetChartsBySection(int sectionId)
        {
            if (!IsAdmin())
            {
                var visibleSection = await _dbContext.DataDashboardSections
                    .Join(
                        _dbContext.DataDashboardDashboards,
                        section => section.DashboardId,
                        dashboard => dashboard.Id,
                        (section, dashboard) => new { section, dashboard })
                    .AnyAsync(x =>
                        x.section.Id == sectionId
                        && !x.section.IsDeleted
                        && x.section.IsActive
                        && !x.dashboard.IsDeleted
                        && x.dashboard.IsPublic);

                if (!visibleSection)
                {
                    return [];
                }
            }

            var charts = await _dbContext.DataDashboardCharts
                .Where(c => c.SectionId == sectionId && !c.IsDeleted)
                .Include(c => c.ChartType)
                .OrderBy(c => c.DisplayOrder)
                .ToListAsync();

            if (IsAdmin())
            {
                return charts;
            }

            return charts.Where(c => c.IsActive).ToList();
        }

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

        private bool IsAdmin()
        {
            var claimsValue = _httpContextAccessor.HttpContext?.Items[ClaimsMiddleware.HttpContextClaimsKey];
            if (claimsValue is not IEnumerable<string> claims)
            {
                return false;
            }

            return claims.Any(c => c.Equals(AdminClaim, StringComparison.OrdinalIgnoreCase));
        }
    }
}
