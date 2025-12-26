using UnifiedPlatform.Models.DataDashboardSchema;
using UnifiedPlatform.WebApi.Modules.DataDashboard.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DataDashboard.Services
{
    public interface ICategoriesService
    {
        Task<List<DataDashboardCategory>> GetAllCategories(string? applicationCode = null);
        Task<DataDashboardCategory?> GetCategoryById(int id);
        Task<DataDashboardCategory> CreateCategory(CategoryViewModel category);
        Task<DataDashboardCategory?> UpdateCategory(CategoryViewModel category);
        Task<bool> SoftDeleteCategory(int id);
    }
}

