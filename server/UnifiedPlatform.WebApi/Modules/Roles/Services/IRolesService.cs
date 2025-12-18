using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;
using UnifiedPlatform.WebApi.Modules.Roles.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Roles.Services
{
    public interface IRolesService
    {
        Task<List<RoleViewModel>> GetRolesAsync();
        Task<RoleViewModel?> GetRoleAsync(int id);
        Task<RoleViewModel> CreateRoleAsync(RoleSubmission role, string user);
        Task UpdateRoleAsync(int id, RoleSubmission role, string user);
        Task DeleteRoleAsync(int id, string user);
        Task<List<NavigationRouteViewModel>> GetNavigationRoutesAsync();
    }
}
