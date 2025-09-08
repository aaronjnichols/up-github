using UnifiedPlatform.WebApi.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.CurrentUser.Services
{
    public class NavigationMenuService : INavigationMenuService
    {
        /// <inheritdoc/>
        public List<UserNavItemViewModel> GetUserNavItems(HttpContext context)
        {
            var navItems = GetDefaultNavItems();

            // TODO: update security groups

            if (context.User.IsInRole("Domain Users"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Argos Import Manager",
                    Address = "https://argosimportmanager.atwell-group.com/",
                    IconCode = "print"
                });
            }

            if (context.User.IsInRole("Domain Users"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Agent Management",
                    Address = "https://agentmanagement.atwell-group.com/",
                    IconCode = "engineering"
                });

                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Forecast Tool",
                    Address = "https://forecasttooltest.atwell-group.com/",
                    IconCode = "partly_cloudy_day"
                });
            }

            if (context.User.IsInRole("Domain Users"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Change Control",
                    Address = "https://changecontrol.atwell-group.com/",
                    IconCode = "list_alt_check"
                });
            }

            if (context.User.IsInRole("Domain Users"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Employee Management",
                    Address = "https://EM.atwell-group.com/",
                    IconCode = "groups"
                });
            }

            if (context.User.IsInRole("Secure Vendor Users"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Secure Vendors",
                    Address = "https://securevendors.atwell-group.com/",
                    IconCode = "recent_actors"
                });
            }

            if (context.User.IsInRole("Domain Users"))
            {
                navItems.Add(
                new UserNavItemViewModel
                {
                    Name = "Timesheet Approval",
                    Address = "https://timesheetapproval.atwell-group.com/",
                    IconCode = "punch_clock"
                });
            }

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
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Project Locator",
                        Address = "https://projectlocator.atwell-group.com",
                        IconCode = "manage_search",
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Project Mapper",
                        Address = "https://projectmapper.atwell-group.com",
                        IconCode = "globe_location_pin",
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Project Review",
                        Address = "https://projectreview.atwell-group.com",
                        IconCode = "contract_edit",
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Project Summary Search",
                        Address = "https://projectsummarysearch.atwell-group.com",
                        IconCode = "search_insights",
                    },
                    new UserNavItemViewModel
                    {
                        Name = "PTO Dashboard",
                        Address = "https://PTO.atwell.com",
                        IconCode = "event_note"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Purchases",
                        Address = "https://purchases.atwell-group.com",
                        IconCode = "attach_money"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Vision",
                        Address = "http://vision/vision",
                        IconCode = "vision"
                    },
                    new UserNavItemViewModel
                    {
                        Name = "Vision Certification Map",
                        Address = "https://licensing.atwell-group.com",
                        IconCode = "map"
                    }
                };
        }

    }
}
