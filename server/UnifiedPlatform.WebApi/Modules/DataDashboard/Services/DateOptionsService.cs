using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Middleware;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class DateOptionsService : IDateOptionsService
    {
        private const string AdminClaim = "ESGDASHBOARD_ADMIN";
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public DateOptionsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService, IHttpContextAccessor httpContextAccessor)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<List<DataDashboardDateOption>> GetByDashboard(int dashboardId)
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

            return await _dbContext.DataDashboardDateOptions
                .Where(o => o.DashboardId == dashboardId && !o.IsDeleted && o.SectionId == null)
                .OrderBy(o => o.DisplayOrder)
                .ToListAsync();
        }

        public async Task<List<DataDashboardDateOption>> GetBySection(int sectionId)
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

            return await _dbContext.DataDashboardDateOptions
                .Where(o => o.SectionId == sectionId && !o.IsDeleted)
                .OrderBy(o => o.DisplayOrder)
                .ToListAsync();
        }

        public async Task<DataDashboardDateOption?> GetById(int id)
        {
            var option = await _dbContext.DataDashboardDateOptions
                .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);

            if (option == null || IsAdmin())
            {
                return option;
            }

            var isPublicDashboard = await _dbContext.DataDashboardDashboards
                .AnyAsync(d => d.Id == option.DashboardId && !d.IsDeleted && d.IsPublic);

            if (!isPublicDashboard)
            {
                return null;
            }

            if (option.SectionId != null)
            {
                var hasActiveSection = await _dbContext.DataDashboardSections.AnyAsync(s =>
                    s.Id == option.SectionId.Value
                    && s.DashboardId == option.DashboardId
                    && !s.IsDeleted
                    && s.IsActive);

                if (!hasActiveSection)
                {
                    return null;
                }
            }

            return option;
        }

        public async Task<DataDashboardDateOption> Create(DateOptionViewModel option)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardDateOption
            {
                DashboardId = option.DashboardId,
                SectionId = option.SectionId,
                Label = option.Label,
                DateRangeType = option.DateRangeType,
                RelativeCode = option.RelativeCode,
                Year = option.Year,
                Month = option.Month,
                Quarter = option.Quarter,
                CustomStartDate = option.CustomStartDate,
                CustomEndDate = option.CustomEndDate,
                DisplayOrder = option.DisplayOrder,
                IsDefault = option.IsDefault,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardDateOptions.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardDateOption?> Update(DateOptionViewModel option)
        {
            var entity = await _dbContext.DataDashboardDateOptions
                .FirstOrDefaultAsync(o => o.Id == option.Id && !o.IsDeleted);
            if (entity == null) return null;

            entity.Label = option.Label;
            entity.DateRangeType = option.DateRangeType;
            entity.RelativeCode = option.RelativeCode;
            entity.Year = option.Year;
            entity.Month = option.Month;
            entity.Quarter = option.Quarter;
            entity.CustomStartDate = option.CustomStartDate;
            entity.CustomEndDate = option.CustomEndDate;
            entity.DisplayOrder = option.DisplayOrder;
            entity.IsDefault = option.IsDefault;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDelete(int id)
        {
            var entity = await _dbContext.DataDashboardDateOptions.FindAsync(id);
            if (entity == null || entity.IsDeleted) return false;

            entity.IsDeleted = true;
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
