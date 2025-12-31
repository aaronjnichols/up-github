using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectReview.Services;
using UnifiedPlatform.WebApi.Modules.ProjectReview.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectReview.Endpoints
{
    public static class Chargeability
    {
        public static void AddChargeabilityEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/chargeability"), Get)
                                    .RequireAuthorization()
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden); ;

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/chargeability/summaries"), GetWeekSummaries)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/chargeability/weeklychargeabilityreport"), GetWeeklyChargeabilityReport)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();
        }

        public static async Task<IResult> Get(IChargeabilityService chargeabilityService,
                                              IEmployeesService employeesService,
                                              ICurrentUserService currentUserService,
                                              string projectManager)
        {
            var username = currentUserService.GetCurrentUser();
            Employee? currentEmployee = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployee == null) return Results.BadRequest("Current employee not found.");
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                bool currentEmployeeIsAdmin = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (!currentEmployeeIsAdmin)
                {
                    //logger.LogWarning($"{User.Identity.Name} tried to load Chargeability for {projectManager} but is not allowed.");
                    return Results.BadRequest("Current employee is not an admin.");
                }

                projectManagerEmployeeNumber = projectManager;
            }

            List<Employee> employees = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);

            var chargeabilityResults = chargeabilityService.GetChargeabilityResultsAsync(projectManager, currentEmployee.EmployeeNumber, employees);
            return Results.Ok(chargeabilityResults);
        }


        public static async Task<IResult> GetWeekSummaries(IChargeabilityService chargeabilityService,
                                                          IEmployeesService employeesService,
                                                          ICurrentUserService currentUserService,
                                                          string projectManager)
        {
            var username = currentUserService.GetCurrentUser();
            Employee? currentEmployee = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployee == null) return Results.BadRequest("Current employee not found.");
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                bool currentEmployeeIsAdmin = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (!currentEmployeeIsAdmin)
                {
                    //logger.LogWarning($"{User.Identity.Name} tried to load Chargeability for {projectManager} but is not allowed.");
                    return Results.BadRequest("Current employee is not an admin.");
                }

                projectManagerEmployeeNumber = projectManager;
            }

            List<Employee> employees = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);
            List<ChargeabilityWeekSummaries.ChargeabilityWeekSummaryGrouped>? x = await chargeabilityService.GetChargeabilityWeekSummaryGroupedAsync(employees, currentEmployee);
            return Results.Ok(x);
        }

        public static async Task<IResult> GetWeeklyChargeabilityReport(IEmployeesService employeesService,
                                                                IChargeabilityService chargeabilityService,
                                                                ICurrentUserService currentUserService,
                                                                string projectManager,
                                                                DateTime monday,
                                                                bool exportToExcel = false)
        {
            if (monday.DayOfWeek != DayOfWeek.Monday)
            {
                return Results.BadRequest("Date must be a Monday");
            }
            var username = currentUserService.GetCurrentUser();
            Employee? currentEmployee = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployee == null) return Results.BadRequest("Current employee not found.");
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                bool currentEmployeeIsAdmin = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (!currentEmployeeIsAdmin)
                {
                    //logger.LogWarning($"{User.Identity.Name} tried to load Chargeability for {projectManager} but is not allowed.");
                    return Results.BadRequest("Current employee is not an admin.");
                }

                projectManagerEmployeeNumber = projectManager;
            }

            List<Employee> employees = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);
            var report = await chargeabilityService.GetWeeklyChargeabilityReport(projectManagerEmployeeNumber, monday, employees, exportToExcel);
            return Results.Ok(report);
        }
    }
}
