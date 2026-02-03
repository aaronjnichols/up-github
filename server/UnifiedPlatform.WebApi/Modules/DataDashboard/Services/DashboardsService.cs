using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class DashboardsService : IDashboardsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public DashboardsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardDashboard>> GetAllDashboards(string? applicationCode = null)
        {
            var query = _dbContext.DataDashboardDashboards
                .Where(d => !d.IsDeleted);

            if (!string.IsNullOrEmpty(applicationCode))
            {
                query = query.Where(d => d.ApplicationCode == applicationCode);
            }

            return await query.ToListAsync();
        }

        public async Task<DataDashboardDashboard?> GetDashboardById(int id)
            => await _dbContext.DataDashboardDashboards.FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);

        public async Task<DataDashboardDashboard> CreateDashboard(DashboardViewModel dashboard)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardDashboard
            {
                Name = dashboard.Name,
                ApplicationCode = dashboard.ApplicationCode,
                Description = dashboard.Description,
                IsPublic = dashboard.IsPublic,
                DisplayOrder = dashboard.DisplayOrder,
                ColumnCount = dashboard.ColumnCount > 0 ? dashboard.ColumnCount : 2,
                ShowDateRangePicker = dashboard.ShowDateRangePicker,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };


            _dbContext.DataDashboardDashboards.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardDashboard?> UpdateDashboard(DashboardViewModel dashboard)
        {
            var entity = await _dbContext.DataDashboardDashboards
                .FirstOrDefaultAsync(d => d.Id == dashboard.Id && !d.IsDeleted);

            if (entity == null) return null;

            entity.Name = dashboard.Name;
            entity.Description = dashboard.Description;
            entity.IsPublic = dashboard.IsPublic;
            entity.DisplayOrder = dashboard.DisplayOrder;
            entity.ColumnCount = dashboard.ColumnCount > 0 ? dashboard.ColumnCount : entity.ColumnCount;
            entity.ShowDateRangePicker = dashboard.ShowDateRangePicker;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();


            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteDashboard(int id)
        {
            var dashboard = await _dbContext.DataDashboardDashboards.FindAsync(id);
            if (dashboard == null || dashboard.IsDeleted) return false;

            dashboard.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
