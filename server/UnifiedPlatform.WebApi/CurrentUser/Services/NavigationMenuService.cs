using UnifiedPlatform.WebApi.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.CurrentUser.Services
{
    public class NavigationMenuService : INavigationMenuService
    {
        /// <inheritdoc/>
        public List<UserNavItemViewModel> GetUserNavItems(HttpContext context)
        {
            var navItems = GetDefaultNavItems();


            if (context.User.IsInRole("ACCT"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Argos Import Manager",
                    Address = "https://argosimportmanager.atwell-group.com/",
                    IconCode = "print",
                    Code = "argos"
                });
            }

            if (context.User.IsInRole("P&E-Projects-Modify"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Agent Management",
                    Address = "https://agentmanagement.atwell-group.com/",
                    IconCode = "engineering",
                    Code = "agent"
                });

                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Forecast Tool",
                    Address = "https://forecasttooltest.atwell-group.com/",
                    IconCode = "partly_cloudy_day",
                    Code = "forecast"
                });
            }

            if (context.User.IsInRole("IT"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Change Control",
                    Address = "https://changecontrol.atwell-group.com/",
                    IconCode = "list_alt_check",
                    Code = "change"
                });
            }

            if (context.User.IsInRole("IT"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Employee Management",
                    Address = "https://EM.atwell-group.com/",
                    IconCode = "group_add",
                    Code = "em"
                });
            }

            if (context.User.IsInRole("Secure Vendor Users"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Secure Vendors",
                    Address = "https://securevendors.atwell-group.com/",
                    IconCode = "recent_actors",
                    Code = "vendors"
                });
            }

            if (context.User.IsInRole("IT"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Timesheet Approval",
                    Address = "https://timesheetapproval.atwell-group.com/",
                    IconCode = "punch_clock",
                    Code = "timesheet"
                });
            }

#if DEBUG
            navItems.Add(
            new UserNavItemViewModel
            {
                Name = "Component Showcase",
                Address = "",
                IconCode = "category",
                Code = "demo"
            });
#endif

            return navItems.OrderBy(x => x.Name).ToList();
        }

        private List<UserNavItemViewModel> GetDefaultNavItems()
        {
            return new List<UserNavItemViewModel>
                {
                    new UserNavItemViewModel
                    {
                        Name = "Employee Directory",
                        Address = "https://employees.atwell-group.com",
                        IconCode = "groups",
                        Code= "empdir"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Project Locator",
                        Address = "https://projectlocator.atwell-group.com",
                        IconCode = "manage_search",
                        Code="locator"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Project Mapper",
                        Address = "https://projectmapper.atwell-group.com",
                        IconCode = "globe_location_pin",
                        Code="mapper"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Project Review",
                        Address = "https://projectreview.atwell-group.com",
                        IconCode = "contract_edit",
                        Code="review"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Project Summary Search",
                        Address = "https://projectsummarysearch.atwell-group.com",
                        IconCode = "search_insights",
                        Code="summary"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "PTO Dashboard",
                        Address = "",
                        IconCode = "travel",
                        Code="pto"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Purchases",
                        Address = "https://purchases.atwell-group.com",
                        IconCode = "attach_money",
                        Code="purchases"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Vision",
                        Address = "http://vision/vision",
                        IconCode = "vision",
                        Code="vision"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Vision Certification Map",
                        Address = "https://licensing.atwell-group.com",
                        IconCode = "map",
                        Code="cert"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "New Projects",
                        Address = "",
                        IconCode = "calendar_today",
                        Code="new-projects"
                    }
                };
        }

    }
}
