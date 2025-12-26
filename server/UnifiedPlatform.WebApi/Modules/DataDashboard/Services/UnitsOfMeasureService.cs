using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class UnitsOfMeasureService : IUnitsOfMeasureService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public UnitsOfMeasureService(
            UnifiedPlatformDataContext dbContext,
            ICurrentUserService currentUserService
        )
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DataDashboardUnitsOfMeasure>> GetAllUnitsOfMeasure()
        {
            return await _dbContext.DataDashboardUnitsOfMeasures
                .Where(u => !u.IsDeleted)
                .ToListAsync();
        }

        public async Task<DataDashboardUnitsOfMeasure?> GetUnitsOfMeasureById(int id)
        {
            return await _dbContext.DataDashboardUnitsOfMeasures
                .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
        }

        public async Task<DataDashboardUnitsOfMeasure> CreateUnitsOfMeasure(UnitsOfMeasureViewModel unitsOfMeasure)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DataDashboardUnitsOfMeasure
            {
                Name = unitsOfMeasure.Name,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser
            };

            _dbContext.DataDashboardUnitsOfMeasures.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardUnitsOfMeasure?> UpdateUnitsOfMeasure(UnitsOfMeasureViewModel unitsOfMeasure)
        {
            var entity = await _dbContext.DataDashboardUnitsOfMeasures
                .FirstOrDefaultAsync(u => u.Id == unitsOfMeasure.Id && !u.IsDeleted);

            if (entity == null)
                return null;

            entity.Name = unitsOfMeasure.Name;
            entity.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            entity.ModifiedBy = _currentUserService.GetCurrentUser();

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteUnitsOfMeasure(int id)
        {
            var unitsOfMeasure = await _dbContext.DataDashboardUnitsOfMeasures.FindAsync(id);

            if (unitsOfMeasure == null || unitsOfMeasure.IsDeleted)
                return false;

            unitsOfMeasure.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
