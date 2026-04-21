using UnifiedPlatform.Common.Results;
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
                                    .Produces<string>(StatusCodes.Status200OK)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .Produces<string>(StatusCodes.Status404NotFound)
                                    .RequireAuthorization();
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employees/project-managers"), GetProjectManagers)
                                    .Produces<List<Employee>>(StatusCodes.Status200OK)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();
        }

        public static async Task<IResult> GetEmployeeNumber(IEmployeesService employeesService, ICurrentUserService userService)
        {
            string username = userService.GetCurrentUser();
            var employeeResult = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);

            return employeeResult.Match(
                onSuccess: employee => Results.Ok(employee.EmployeeNumber),
                onFailure: error => error.ToProblemResult(StatusCodes.Status404NotFound));
        }

        public static async Task<IResult> GetProjectManagers(IUserContext userContext)
        {
            var projectManagersResult = await userContext.GetProjectManagers();

            return projectManagersResult.Match(
                onSuccess: projectManagers => Results.Ok(projectManagers),
                onFailure: error => error.ToProblemResult());
        }
    }
}
