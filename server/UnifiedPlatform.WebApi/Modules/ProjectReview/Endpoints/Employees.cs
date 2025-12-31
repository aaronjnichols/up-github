using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Security;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Endpoints
{
    public static class Employees
    {
        public static void AddEmployeeEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employees/me"), GetEmployeeNumber)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employees/project-managers"), GetProjectManagers)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();
        }

        public static async Task<IResult> GetEmployeeNumber(IEmployeesService employeesService, ICurrentUserService userService)
        {
            string username = userService.GetCurrentUser();
            Employee? emp = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (emp == null)
            {
                return Results.NotFound($"Employee not found for {username}.");
            }
            return Results.Ok(emp.EmployeeNumber);
        }

        public static async Task<IResult> GetProjectManagers(IUserContext userContext)
        {
            return Results.Ok(await userContext.GetProjectManagers());
        }
    }
}
