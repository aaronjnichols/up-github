using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.PTO.Services;
using UnifiedPlatform.WebApi.PTO.ViewModels;

namespace UnifiedPlatform.WebApi.PTO.Endpoints
{
    public static class PTOEmployeeEndpoints
    {
        public static void AddPTOEmployeeEndpoints(this WebApplication app)
        {
            app.MapGet("/pto/employee/all", GetEmployees)
                .WithName("GetPTOEmployees")
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/employee/{id}", GetEmployeeByIdOrUsername)
                .WithName("GetPTOEmployeeByIdOrUsername")
                .Produces<PTOEmployee>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/employees/{ids}", GetEmployeesById)
                .WithName("GetPTOEmployeesById")
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/employee/IsAdmin/{id}", EmployeeIsAdmin)
                .WithName("PTOEmployeeIsAdmin")
                .Produces<bool>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/employee/IsAdminAsst/{id}", EmployeeIsAdminAsst)
                .WithName("PTOEmployeeIsAdminAsst")
                .Produces<bool>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/employee/IsDirector/{id}", EmployeeIsDirector)
                .WithName("PTOEmployeeIsDirector")
                .Produces<bool>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/employee/direct/{id}", GetDirectlySupervisedEmployees)
                .WithName("GetDirectlySupervisedPTOEmployees")
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden)
                .RequireAuthorization("PTOAdminOnly");

            app.MapGet("/pto/employee/all/{id}", GetEmployeesUnderSupervisor)
                .WithName("GetPTOEmployeesUnderSupervisor")
                .Produces<IEnumerable<PTOEmployee>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden)
                .RequireAuthorization("PTOAdminOnly");

            app.MapPost("/pto/employee/AddAdmin/{id}", AddPTOAdmin)
                .WithName("AddPTOAdmin")
                .Produces<PTOEmployee>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden)
                .RequireAuthorization("PTOAdminOnly");

            app.MapPost("/pto/employee/DeleteAdmin/{id}", DeletePTOAdmin)
                .WithName("DeletePTOAdmin")
                .Produces<PTOEmployee>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden)
                .RequireAuthorization("PTOAdminOnly");

            app.MapPost("/pto/delegate/add/{id}", AddPTODelegate)
                .WithName("AddPTODelegate")
                .Produces<PTODelegate>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden)
                .RequireAuthorization("PTOAdminOnly");

            app.MapPost("/pto/delegate/delete/{id}", DeletePTODelegate)
                .WithName("DeletePTODelegate")
                .Produces<PTODelegate>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized)
                .Produces<string>(StatusCodes.Status403Forbidden)
                .RequireAuthorization("PTOAdminOnly");

            app.MapGet("/pto/delegate/all", GetPTODelegates)
                .WithName("GetDelegates")
                .Produces<IEnumerable<PTODelegate>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/delegate/{id}", GetPTODelegatesById)
                .WithName("GetDelegatesById")
                .Produces<PTODelegate>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/delegate/calendar/{id}", GetPTODelegatesByIdForCalendar)
                .WithName("GetDelegatesByIdForCalendar")
                .Produces<PTODelegate>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);

            app.MapGet("/pto/holiday", GetHolidays)
                .WithName("GetHolidays")
                .Produces<IEnumerable<PTOHoliday>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status401Unauthorized);
        }

        public static async Task<IResult> GetEmployees(IEmployeesService employeesService)
        {
            var employees = await employeesService.GetEmployeesAsync();
            return Results.Ok(employees);
        }

        public static async Task<IResult> GetEmployeeByIdOrUsername(IEmployeesService employeesService, string id)
        {
            PTOEmployee employee = await employeesService.GetEmployeeByIdOrUsernameAsync(id);
            return Results.Ok(employee);
        }

        public static async Task<IResult> GetEmployeesById(IEmployeesService employeesService, [FromBody] List<string> ids)
        {
            IEnumerable<PTOEmployee> employees = await employeesService.GetEmployeesByIdAsync(ids);
            return Results.Ok(employees);
        }

        public static async Task<IResult> EmployeeIsAdmin(IEmployeesService employeesService, string id)
        {
            Boolean isAdmin = await employeesService.EmployeeIsAdminAsync(id);
            return Results.Ok(isAdmin);
        }
        public static async Task<IResult> EmployeeIsAdminAsst(IEmployeesService employeesService, string id)
        {
            Boolean isAdminAsst = await employeesService.EmployeeIsAdminAsstAsync(id);
            return Results.Ok(isAdminAsst);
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

        public static async Task<IResult> AddPTOAdmin(IEmployeesService employeesService, string id)
        {
            await employeesService.AddAdmin(id);
            return Results.Created($"/pto/employee/AddAdmin/{id}", id);
        }

        public static async Task<IResult> DeletePTOAdmin(IEmployeesService employeesService, string id)
        {
            await employeesService.DeleteAdmin(id);
            return Results.NoContent();
        }

        public static async Task<IResult> AddPTODelegate(IEmployeesService employeesService, string id)
        {
            await employeesService.AddAdmin(id);
            return Results.Created($"/pto/employee/AddDelegate/{id}", id);
        }

        public static async Task<IResult> DeletePTODelegate(IEmployeesService employeesService, string id)
        {
            await employeesService.AddAdmin(id);
            return Results.NoContent();
        }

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

        public static async Task<IResult> GetHolidays(IRequestsService requestsService)
        {
            IEnumerable<PTOHoliday> holidays = await requestsService.GetHolidaysAsync();
            return Results.Ok(holidays);
        }
    }
}
