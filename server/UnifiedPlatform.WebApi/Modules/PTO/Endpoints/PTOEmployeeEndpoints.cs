using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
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
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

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
               .RequireAuthorization("PTOAdminOnly");

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/delegate/delete/{id}"), DeletePTODelegate)
               .WithName("DeletePTODelegate")
               .Produces<PTODelegate>(StatusCodes.Status200OK)
               .Produces<string>(StatusCodes.Status400BadRequest)
               .Produces<string>(StatusCodes.Status401Unauthorized)
               .Produces<string>(StatusCodes.Status403Forbidden)
               .RequireAuthorization("PTOAdminOnly");
        }

        public static async Task<IResult> GetEmployees(IEmployeesService employeesService,
                                                       IClaimsService claimsService,
                                                       ICurrentUserService currentUserService,
                                                       HttpContext httpContext)
        {
            var username = currentUserService.GetCurrentUser();

            var employee = await employeesService.GetEmployeeByIdOrUsernameAsync(username);
            if (employee == null) { return Results.Unauthorized(); }

            bool isAdmin = await claimsService.HasClaimAsync(username, "PTO_ADMIN");

            if (employee == null || !isAdmin)
            {
                return Results.Unauthorized();
            }

            var employees = await employeesService.GetEmployeesAsync();
            return Results.Ok(employees);
        }

        public static async Task<IResult> GetEmployeeByIdOrUsername(IEmployeesService employeesService, string id)
        {
            PTOEmployee? employee = await employeesService.GetEmployeeByIdOrUsernameAsync(id);
            if (employee == null) { return Results.NotFound(); }
            return Results.Ok(employee);
        }

        public static async Task<IResult> GetEmployeesById(IEmployeesService employeesService, [FromBody] List<string> ids)
        {
            IEnumerable<PTOEmployee> employees = await employeesService.GetEmployeesByIdAsync(ids);
            return Results.Ok(employees);
        }

        public static async Task<IResult> EmployeeIsDirector(IEmployeesService employeesService, string id)
        {
            Boolean isDirector = await employeesService.EmployeeIsDirectorAsync(id);
            return Results.Ok(isDirector);
        }

        public static async Task<IResult> GetDirectlySupervisedEmployees(IEmployeesService employeesService, string id)
        {
            IEnumerable<PTOEmployee> employees = await employeesService.GetDirectlySupervisedEmployeesAsync(id);
            return Results.Ok(employees);
        }

        public static async Task<IResult> GetEmployeesUnderSupervisor(IEmployeesService employeesService, string id)
        {
            IEnumerable<PTOEmployee> employees = await employeesService.GetEmployeesUnderSupervisorAsync(id);
            return Results.Ok(employees);
        }

        #region PTO Delegates

        public static async Task<IResult> GetPTODelegates(IEmployeesService employeesService)
        {
            IEnumerable<PTODelegate> delegates = await employeesService.GetDelegatesAsync();
            return Results.Ok(delegates);
        }

        public static async Task<IResult> GetPTODelegatesById(IEmployeesService employeesService, int id)
        {
            IEnumerable<PTOEmployee> dgs = await employeesService.GetDelegatesByIdAsync(id);
            return Results.Ok(dgs);
        }

        public static async Task<IResult> GetPTODelegatesByIdForCalendar(IEmployeesService employeesService, int id)
        {
            IEnumerable<PTOEmployee> dgs = await employeesService.GetDelegatesByIdForCalendarAsync(id);
            return Results.Ok(dgs);
        }


        public static async Task<IResult> AddPTODelegate(IEmployeesService employeesService, PTODelegate dg)
        {
            await employeesService.AddDelegateAsync(dg);
            return Results.Created($"/pto/employee/add", dg);
        }

        public static async Task<IResult> DeletePTODelegate(IEmployeesService employeesService, int id)
        {
            await employeesService.DeleteDelegateAsync(id);
            return Results.NoContent();
        }

        #endregion PTO Delegates
    }
}
