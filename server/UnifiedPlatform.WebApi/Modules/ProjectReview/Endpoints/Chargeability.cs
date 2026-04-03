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
                return currentEmployeeResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);

            var currentEmployee = currentEmployeeResult.Value;
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                var isAdminResult = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (isAdminResult.IsFailure || !isAdminResult.Value)
                {
                    return Error.Validation("Current employee is not an admin.").ToProblemResult();
                }

                projectManagerEmployeeNumber = projectManager;
            }

            var employeesResult = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);
            if (employeesResult.IsFailure)
                return employeesResult.Error.ToProblemResult();

            var chargeabilityResult = await chargeabilityService.GetChargeabilityResultsAsync(projectManager, currentEmployee.EmployeeNumber, employeesResult.Value);

            return chargeabilityResult.Match(
                onSuccess: results => Results.Ok(results),
                onFailure: error => error.ToProblemResult());
        }

        public static async Task<IResult> GetWeekSummaries(IChargeabilityService chargeabilityService,
                                                          IEmployeesService employeesService,
                                                          ICurrentUserService currentUserService,
                                                          string projectManager)
        {
            var username = currentUserService.GetCurrentUser();
            var currentEmployeeResult = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployeeResult.IsFailure)
                return currentEmployeeResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);

            var currentEmployee = currentEmployeeResult.Value;
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                var isAdminResult = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (isAdminResult.IsFailure || !isAdminResult.Value)
                {
                    return Error.Validation("Current employee is not an admin.").ToProblemResult();
                }

                projectManagerEmployeeNumber = projectManager;
            }

            var employeesResult = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);
            if (employeesResult.IsFailure)
                return employeesResult.Error.ToProblemResult();

            var summaryResult = await chargeabilityService.GetChargeabilityWeekSummaryGroupedAsync(employeesResult.Value, currentEmployee);

            return summaryResult.Match(
                onSuccess: summary => Results.Ok(summary),
                onFailure: error => error.ToProblemResult());
        }

        public static async Task<IResult> GetWeeklyChargeabilityReport(IEmployeesService employeesService,
                                                                IChargeabilityService chargeabilityService,
                                                                ICurrentUserService currentUserService,
                                                                string projectManager,
                                                                DateTime monday)
        {
            if (monday.DayOfWeek != DayOfWeek.Monday)
            {
                return Error.Validation("Date must be a Monday").ToProblemResult();
            }

            var username = currentUserService.GetCurrentUser();
            var currentEmployeeResult = await employeesService.GetEmployeeFromUsernameOrEmployeeNumber(username);
            if (currentEmployeeResult.IsFailure)
                return currentEmployeeResult.Error.ToProblemResult(StatusCodes.Status400BadRequest);

            var currentEmployee = currentEmployeeResult.Value;
            string projectManagerEmployeeNumber = currentEmployee.EmployeeNumber;

            if (!string.IsNullOrWhiteSpace(projectManager))
            {
                var isAdminResult = await employeesService.IsEmployeeAdmin(currentEmployee);

                if (isAdminResult.IsFailure || !isAdminResult.Value)
                {
                    return Error.Validation("Current employee is not an admin.").ToProblemResult();
                }

                projectManagerEmployeeNumber = projectManager;
            }

            var employeesResult = await employeesService.GetEmployeesUnderProjectManager(projectManagerEmployeeNumber);
            if (employeesResult.IsFailure)
                return employeesResult.Error.ToProblemResult();

            var reportResult = await chargeabilityService.GetWeeklyChargeabilityReport(projectManagerEmployeeNumber, monday, employeesResult.Value);

            return reportResult.Match(
                onSuccess: report => Results.Ok(report),
                onFailure: error => error.ToProblemResult());
        }
    }
}
