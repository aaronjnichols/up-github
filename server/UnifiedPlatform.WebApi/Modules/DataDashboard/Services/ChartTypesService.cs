using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class ChartTypesService : IChartTypesService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public ChartTypesService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardChartType>> GetAllChartTypes()
            => await _dbContext.DataDashboardChartTypes.Where(c => !c.IsDeleted).ToListAsync();

        public async Task<DataDashboardChartType?> GetChartTypeById(int id)
            => await _dbContext.DataDashboardChartTypes.FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

        public async Task<DataDashboardChartType> CreateChartType(ChartTypeViewModel chartType)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardChartType
            {
                Code = chartType.Code,
                Name = chartType.Name,
                Description = chartType.Description,
                IsActive = chartType.IsActive,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardChartTypes.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardChartType?> UpdateChartType(ChartTypeViewModel chartType)
        {
            var entity = await _dbContext.DataDashboardChartTypes
                .FirstOrDefaultAsync(c => c.Id == chartType.Id && !c.IsDeleted);

            if (entity == null) return null;

            entity.Code = chartType.Code;
            entity.Name = chartType.Name;
            entity.Description = chartType.Description;
            entity.IsActive = chartType.IsActive;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteChartType(int id)
        {
            var chartType = await _dbContext.DataDashboardChartTypes.FindAsync(id);
            if (chartType == null || chartType.IsDeleted) return false;

            chartType.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
