using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.CurrentUser.Services
{
    public class NavigationMenuService : INavigationMenuService
    {
        private readonly string unifiedPlatformConnectionString;

        public NavigationMenuService(IConfigurationService configurationService)
        {
            unifiedPlatformConnectionString = configurationService.UnifiedPlatformConnectionString;
        }

        /// <inheritdoc/>
        public List<NavigationRouteViewModel> GetNavItems()
        {
            string sql = """
                         SELECT [Id]
                               ,[Name]
                               ,[Description]
                               ,[RouteCode]
                               ,[IconCode]
                               ,[ExternalURI]
                               ,[SecurityGroup]
                               ,[OpenInNewTab]
                               ,[IsEnabled]
                               ,[IsBeta]
                         FROM NavigationRoutes
                         WHERE IsEnabled = 1
                         """;

            using (var connection = new SqlConnection(unifiedPlatformConnectionString))
            {
                connection.Open();
                List<NavigationRouteViewModel> navItems = (connection.Query<NavigationRouteViewModel>(sql)).ToList();
                return navItems;
            }
        }

        /// <inheritdoc/>
        public List<NavigationRouteViewModel> GetUserNavItems(HttpContext context)
        {
            List<NavigationRouteViewModel> allNavItems = GetNavItems();
            List<NavigationRouteViewModel> navItems = new List<NavigationRouteViewModel>();

            foreach (var navItem in allNavItems)
            {
                if (context.User.IsInRole(navItem.SecurityGroup))
                {
                    navItems.Add(navItem);
                }
            }

            return navItems.OrderBy(x => x.Name).ToList();
        }
    }
}
