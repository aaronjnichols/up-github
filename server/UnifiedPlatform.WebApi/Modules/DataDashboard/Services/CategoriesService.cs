using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public class CategoriesService : ICategoriesService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public CategoriesService(
            UnifiedPlatformDataContext dbContext
        )
        {
            _dbContext = dbContext;
        }

        public async Task<List<DataDashboardCategory>> GetAllCategories(string? applicationCode = null)
        {
            var query = _dbContext.DataDashboardCategories
                .Where(c => !c.IsDeleted);

            if (!string.IsNullOrEmpty(applicationCode))
            {
                query = query.Where(c => c.ApplicationCode == applicationCode);
            }

            return await query.ToListAsync();
        }

        public async Task<DataDashboardCategory?> GetCategoryById(int id)
        {
            return await _dbContext.DataDashboardCategories
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);
        }

        public async Task<DataDashboardCategory> CreateCategory(CategoryViewModel category)
        {
            var entity = new DataDashboardCategory
            {
                ApplicationCode = category.ApplicationCode,
                Name = category.Name,
            };

            _dbContext.DataDashboardCategories.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DataDashboardCategory?> UpdateCategory(CategoryViewModel category)
        {
            var entity = await _dbContext.DataDashboardCategories
                .FirstOrDefaultAsync(c => c.Id == category.Id && !c.IsDeleted);

            if (entity == null)
                return null;

            entity.Name = category.Name;

            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<bool> SoftDeleteCategory(int id)
        {
            var category = await _dbContext.DataDashboardCategories.FindAsync(id);

            if (category == null || category.IsDeleted)
                return false;

            category.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}

