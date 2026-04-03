using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.PTO.Security;
using UnifiedPlatform.WebApi.Modules.PTO.Services;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.PTO
{
    public static class PTOEmployeeEndpoints
    {
        public static void AddPTOEmployeeEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employee/all"), GetEmployees)
                .WithName("GetPTOEmployees")
                .Produces<IEnumerable<PTOEmployeesViewModel>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .RequireAuthorization(PTOAuthorizationPolicies.PTOAdminOnly);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employee/{id}"), GetEmployeeByIdOrUsername)
                .WithName("GetPTOEmployeeByIdOrUsername")
                .Produces<PTOEmployee>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employees/{ids}"), GetEmployeesById)
                .WithName("GetPTOEmployeesById")
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employee/IsDirector/{id}"), EmployeeIsDirector)
                .WithName("PTOEmployeeIsDirector")
                .Produces<bool>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employee/direct/{id}"), GetDirectlySupervisedEmployees)
                .WithName("GetDirectlySupervisedPTOEmployees")
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employee/indirect/{id}"), GetEmployeesUnderSupervisor)
                .WithName("GetPTOEmployeesUnderSupervisor")
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employee/indirect/two-level/{id}"), GetIndirectlySupervisedEmployees)
                .WithName("GetPTOEmployeesUnderSupervisorTwoLevels")
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/delegate/all"), GetPTODelegates)
               .WithName("GetDelegates")
               .Produces<IEnumerable<PTODelegate>>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/delegate/{id}"), GetPTODelegatesById)
               .WithName("GetDelegatesById")
               .Produces<PTODelegate>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/delegate/calendar/{id}"), GetPTODelegatesByIdForCalendar)
               .WithName("GetDelegatesByIdForCalendar")
               .Produces<PTODelegate>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/delegate/add"), AddPTODelegate)
               .WithName("AddPTODelegate")
               .Produces<PTODelegate>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden)
               .RequireAuthorization(PTOAuthorizationPolicies.PTOAdminOnly);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/delegate/delete/{id}"), DeletePTODelegate)
               .WithName("DeletePTODelegate")
               .Produces<PTODelegate>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden)
               .RequireAuthorization(PTOAuthorizationPolicies.PTOAdminOnly);
        }

        public static async Task<IResult> GetEmployees(IEmployeesService employeesService,
                                                       IClaimsService claimsService,
                                                       ICurrentUserService currentUserService)
        {
            var employeesResultList = await employeesService.GetEmployeesAsync();
            return employeesResultList.Match(
                onSuccess: employees => Results.Ok(employees),
                onFailure: error => error.ToProblemResult());
        }

        public static async Task<IResult> GetEmployeeByIdOrUsername(IEmployeesService employeesService, string id)
        {
            var employeeResult = await employeesService.GetEmployeeByIdOrUsernameAsync(id);

            return employeeResult.Match(
                onSuccess: employee => Results.Ok(employee),
                onFailure: error => error.Code == "NotFound"
                    ? error.ToProblemResult(StatusCodes.Status404NotFound)
                    : error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        public static async Task<IResult> GetEmployeesById(IEmployeesService employeesService, [FromBody] List<string> ids)
        {
            var employeesResult = await employeesService.GetEmployeesByIdAsync(ids);

            return employeesResult.Match(
                onSuccess: employees => Results.Ok(employees),
                onFailure: error => error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        public static async Task<IResult> EmployeeIsDirector(IEmployeesService employeesService, string id)
        {
            var isDirectorResult = await employeesService.EmployeeIsDirectorAsync(id);

            return isDirectorResult.Match(
                onSuccess: isDirector => Results.Ok(isDirector),
                onFailure: error => error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        public static async Task<IResult> GetDirectlySupervisedEmployees(IEmployeesService employeesService, string id)
        {
            var employeesResult = await employeesService.GetDirectlySupervisedEmployeesAsync(id);

            return employeesResult.Match(
                onSuccess: employees => Results.Ok(employees),
                onFailure: error => error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        public static async Task<IResult> GetEmployeesUnderSupervisor(IEmployeesService employeesService, string id)
        {
            var employeesResult = await employeesService.GetEmployeesUnderSupervisorAsync(id);

            return employeesResult.Match(
                onSuccess: employees => Results.Ok(employees),
                onFailure: error => error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        public static async Task<IResult> GetIndirectlySupervisedEmployees(IEmployeesService employeesService, string id)
        {
            var employeesResult = await employeesService.GetIndirectlySupervisedEmployeesAsync(id);

            return employeesResult.Match(
                onSuccess: employees => Results.Ok(employees),
                onFailure: error => Results.BadRequest(error.Description));
        }

        #region PTO Delegates

        public static async Task<IResult> GetPTODelegates(IEmployeesService employeesService)
        {
            var delegatesResult = await employeesService.GetDelegatesAsync();

            return delegatesResult.Match(
                onSuccess: delegates => Results.Ok(delegates),
                onFailure: error => error.ToProblemResult());
        }

        public static async Task<IResult> GetPTODelegatesById(IEmployeesService employeesService, int id)
        {
            var delegatesResult = await employeesService.GetDelegatesByIdAsync(id);

            return delegatesResult.Match(
                onSuccess: delegates => Results.Ok(delegates),
                onFailure: error => error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        public static async Task<IResult> GetPTODelegatesByIdForCalendar(IEmployeesService employeesService, int id)
        {
            var delegatesResult = await employeesService.GetDelegatesByIdForCalendarAsync(id);

            return delegatesResult.Match(
                onSuccess: delegates => Results.Ok(delegates),
                onFailure: error => error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        public static async Task<IResult> AddPTODelegate(IEmployeesService employeesService, PTODelegate dg)
        {
            var addResult = await employeesService.AddDelegateAsync(dg);

            return addResult.Match(
                onSuccess: () => Results.Created($"/pto/delegate/{dg.Id}", dg),
                onFailure: error => error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        public static async Task<IResult> DeletePTODelegate(IEmployeesService employeesService, int id)
        {
            var deleteResult = await employeesService.DeleteDelegateAsync(id);

            return deleteResult.Match(
                onSuccess: () => Results.NoContent(),
                onFailure: error => error.Code == "NotFound"
                    ? error.ToProblemResult(StatusCodes.Status404NotFound)
                    : error.ToProblemResult(StatusCodes.Status400BadRequest));
        }

        #endregion PTO Delegates
    }
}
