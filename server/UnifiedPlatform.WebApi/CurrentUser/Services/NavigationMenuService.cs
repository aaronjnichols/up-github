using Dapper;
using Microsoft.Data.SqlClient;
using UnifiedPlatform.WebApi.CurrentUser.ViewModels;
using UnifiedPlatform.WebApi.Services;

namespace UnifiedPlatform.WebApi.CurrentUser.Services
{
    public class NavigationMenuService : INavigationMenuService
    {
        private readonly string unifiedPlatformConnectionString;

        public NavigationMenuService(IConnectionStringsService connectionStringsService)
        {
            unifiedPlatformConnectionString = connectionStringsService.UnifiedPlatformConnectionString;
        }

        /// <inheritdoc/>
        public List<NavigationRouteViewModel> GetNavItems()
        {
            string sql = """
                         SELECT [Id]
                               ,[Name]
                               ,[RouteCode]
                               ,[IconCode]
                               ,[ExternalURI]
                               ,[SecurityGroup]
                               ,[OpenInNewTab]
                               ,[IsEnabled]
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
