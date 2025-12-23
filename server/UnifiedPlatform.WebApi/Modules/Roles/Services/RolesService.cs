using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;
using UnifiedPlatform.WebApi.Modules.Roles.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Roles.Services
{
    public class RolesService : IRolesService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public RolesService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<RoleViewModel>> GetRolesAsync()
        {
            return await _dbContext.Roles
                .Where(r => !r.IsDeleted)
                .Select(r => new RoleViewModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    NavigationRoutes = r.NavigationRoutes
                        .Where(n => n.IsEnabled)
                        .Select(n => new NavigationRouteViewModel
                        {
                            Id = n.Id,
                            Name = n.Name,
                            Description = n.Description ?? string.Empty,
                            RouteCode = n.RouteCode,
                            IconCode = n.IconCode ?? string.Empty,
                            ExternalURI = n.ExternalUri ?? string.Empty,
                            SecurityGroups = n.SecurityGroups,
                            OpenInNewTab = n.OpenInNewTab,
                            IsEnabled = n.IsEnabled,
                            IsBeta = n.IsBeta
                        })
                        .OrderBy(x => x.Name)
                        .ThenBy(x => x.IsBeta)
                        .ToList()
                })
                .ToListAsync();
        }

        public async Task<RoleViewModel?> GetRoleAsync(int id)
        {
            var role = await _dbContext.Roles
                .Where(r => r.Id == id && !r.IsDeleted)
                .Select(r => new RoleViewModel
                {
                    Id = r.Id,
                    Name = r.Name,
                    NavigationRoutes = r.NavigationRoutes
                        .Where(n => n.IsEnabled)
                        .Select(n => new NavigationRouteViewModel
                        {
                            Id = n.Id,
                            Name = n.Name,
                            Description = n.Description ?? string.Empty,
                            RouteCode = n.RouteCode,
                            IconCode = n.IconCode ?? string.Empty,
                            ExternalURI = n.ExternalUri ?? string.Empty,
                            SecurityGroups = n.SecurityGroups,
                            OpenInNewTab = n.OpenInNewTab,
                            IsEnabled = n.IsEnabled,
                            IsBeta = n.IsBeta
                        })
                        .OrderBy(x => x.Name)
                        .ThenBy(x => x.IsBeta)
                        .ToList()
                })
                .FirstOrDefaultAsync();

            return role;
        }

        public async Task<RoleViewModel> CreateRoleAsync(RoleSubmission roleSubmission, string user)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var role = new Role
            {
                Name = roleSubmission.Name,
                CreatedUtc = now,
                CreatedBy = user,
                ModifiedUtc = now,
                ModifiedBy = user,
                IsDeleted = false
            };

            if (roleSubmission.NavigationRouteIds.Any())
            {
                var routes = await _dbContext.NavigationRoutes
                    .Where(r => roleSubmission.NavigationRouteIds.Contains(r.Id))
                    .ToListAsync();
                role.NavigationRoutes = routes;
            }

            _dbContext.Roles.Add(role);
            await _dbContext.SaveChangesAsync();

            return new RoleViewModel
            {
                Id = role.Id,
                Name = role.Name,
                NavigationRoutes = role.NavigationRoutes.Select(n => new NavigationRouteViewModel
                {
                    Id = n.Id,
                    Name = n.Name,
                    Description = n.Description ?? string.Empty,
                    RouteCode = n.RouteCode,
                    IconCode = n.IconCode ?? string.Empty,
                    ExternalURI = n.ExternalUri ?? string.Empty,
                    SecurityGroups = n.SecurityGroups,
                    OpenInNewTab = n.OpenInNewTab,
                    IsEnabled = n.IsEnabled,
                    IsBeta = n.IsBeta
                }).ToList()
            };
        }

        public async Task UpdateRoleAsync(int id, RoleSubmission roleSubmission, string user)
        {
            var role = await _dbContext.Roles
                .Include(r => r.NavigationRoutes)
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);
            if (role == null)
            {
                throw new KeyNotFoundException($"Role with ID {id} not found.");
            }

            role.Name = roleSubmission.Name;
            role.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            role.ModifiedBy = user;

            role.NavigationRoutes.Clear();
            if (roleSubmission.NavigationRouteIds.Any())
            {
                var routes = await _dbContext.NavigationRoutes
                    .Where(r => roleSubmission.NavigationRouteIds.Contains(r.Id))
                    .ToListAsync();
                foreach (var route in routes)
                {
                    role.NavigationRoutes.Add(route);
                }
            }

            await _dbContext.SaveChangesAsync();
        }

        public async Task DeleteRoleAsync(int id, string user)
        {
            var role = await _dbContext.Roles.FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);
            if (role == null)
            {
                throw new KeyNotFoundException($"Role with ID {id} not found.");
            }

            role.IsDeleted = true;
            role.ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            role.ModifiedBy = user;

            await _dbContext.SaveChangesAsync();
        }

        public async Task<List<NavigationRouteViewModel>> GetNavigationRoutesAsync()
        {
            return await _dbContext.NavigationRoutes
                .Where(n => n.IsEnabled)
                .Select(n => new NavigationRouteViewModel
                {
                    Id = n.Id,
                    Name = n.Name,
                    Description = n.Description ?? string.Empty,
                    RouteCode = n.RouteCode,
                    IconCode = n.IconCode ?? string.Empty,
                    ExternalURI = n.ExternalUri ?? string.Empty,
                    SecurityGroups = n.SecurityGroups,
                    OpenInNewTab = n.OpenInNewTab,
                    IsEnabled = n.IsEnabled,
                    IsBeta = n.IsBeta
                })
                .ToListAsync();
        }
    }
}
