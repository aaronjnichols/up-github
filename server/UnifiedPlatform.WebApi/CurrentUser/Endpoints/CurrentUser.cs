using UnifiedPlatform.WebApi.CurrentUser.ViewModels;

namespace UnifiedPlatform.WebApi.CurrentUser.Endpoints
{
    public static class CurrentUserEndpoints
    {
        public static void AddCurrentUserEndpoints(this WebApplication app)
        {
            app.MapGet("/users/current", GetCurrentUser)
                .WithName("GetCurrentUser")
                .Produces<UserViewModel>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest);

            app.MapGet("/users/current/nav", GetCurrentUserNav)
                .WithName("GetCurrentUserNav")
                .Produces<UserNavViewModel>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest);
        }

        public static IResult GetCurrentUser(HttpContext httpContext)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Results.BadRequest("Unable to determine current user");
            }

            return Results.Ok(new UserViewModel
            {
                Name = httpContext.User.Identity.Name
            });
        }

        public static IResult GetCurrentUserNav(HttpContext httpContext)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Results.BadRequest("Unable to determine current user");
            }

            return Results.Ok(new UserNavViewModel
            {
                NavItems = new List<UserNavItemViewModel>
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
                }
            });
        }
    }
}
