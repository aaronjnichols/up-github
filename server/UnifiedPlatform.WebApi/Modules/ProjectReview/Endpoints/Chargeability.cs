using UnifiedPlatform.Common.Results;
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
                                    .Produces<List<ChargeabilityResult>>(StatusCodes.Status200OK)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/chargeability/summaries"), GetWeekSummaries)
                                    .Produces<List<ChargeabilityWeekSummaries.ChargeabilityWeekSummaryGrouped>>(StatusCodes.Status200OK)
                                    .Produces<string>(StatusCodes.Status400BadRequest)
                                    .Produces<string>(StatusCodes.Status401Unauthorized)
                                    .Produces<string>(StatusCodes.Status403Forbidden)
                                    .RequireAuthorization();

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/chargeability/weeklychargeabilityreport"), GetWeeklyChargeabilityReport)
                                    .Produces<List<ChargeabilityDailySummaries.ChargeabilityDailySummaryResult>>(StatusCodes.Status200OK)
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
            var currentEmployeeResult = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployeeResult.IsFailure)
                return Results.BadRequest(currentEmployeeResult.Error.Description);

            var currentEmployee = currentEmployeeResult.Value;
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                var isAdminResult = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (isAdminResult.IsFailure || !isAdminResult.Value)
                {
                    return Results.BadRequest("Current employee is not an admin.");
                }

                projectManagerEmployeeNumber = projectManager;
            }

            var employeesResult = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);
            if (employeesResult.IsFailure)
                return Results.Problem(employeesResult.Error.Description);

            var chargeabilityResult = await chargeabilityService.GetChargeabilityResultsAsync(projectManager, currentEmployee.EmployeeNumber, employeesResult.Value);

            return chargeabilityResult.Match(
                onSuccess: results => Results.Ok(results),
                onFailure: error => Results.Problem(error.Description));
        }

        public static async Task<IResult> GetWeekSummaries(IChargeabilityService chargeabilityService,
                                                          IEmployeesService employeesService,
                                                          ICurrentUserService currentUserService,
                                                          string projectManager)
        {
            var username = currentUserService.GetCurrentUser();
            var currentEmployeeResult = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployeeResult.IsFailure)
                return Results.BadRequest(currentEmployeeResult.Error.Description);

            var currentEmployee = currentEmployeeResult.Value;
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                var isAdminResult = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (isAdminResult.IsFailure || !isAdminResult.Value)
                {
                    return Results.BadRequest("Current employee is not an admin.");
                }

                projectManagerEmployeeNumber = projectManager;
            }

            var employeesResult = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);
            if (employeesResult.IsFailure)
                return Results.Problem(employeesResult.Error.Description);

            var summaryResult = await chargeabilityService.GetChargeabilityWeekSummaryGroupedAsync(employeesResult.Value, currentEmployee);

            return summaryResult.Match(
                onSuccess: summary => Results.Ok(summary),
                onFailure: error => Results.Problem(error.Description));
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
            var currentEmployeeResult = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployeeResult.IsFailure)
                return Results.BadRequest(currentEmployeeResult.Error.Description);

            var currentEmployee = currentEmployeeResult.Value;
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                var isAdminResult = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (isAdminResult.IsFailure || !isAdminResult.Value)
                {
                    return Results.BadRequest("Current employee is not an admin.");
                }

                projectManagerEmployeeNumber = projectManager;
            }

            var employeesResult = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);
            if (employeesResult.IsFailure)
                return Results.Problem(employeesResult.Error.Description);

            var reportResult = await chargeabilityService.GetWeeklyChargeabilityReport(projectManagerEmployeeNumber, monday, employeesResult.Value, exportToExcel);

            return reportResult.Match(
                onSuccess: report => Results.Ok(report),
                onFailure: error => Results.Problem(error.Description));
        }
    }
}
