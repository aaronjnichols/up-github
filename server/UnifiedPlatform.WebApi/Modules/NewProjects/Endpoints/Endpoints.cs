using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Models.NewProjects;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;

namespace UnifiedPlatform.WebApi.Modules.NewProjects.Endpoints
{
    public static class Endpoints
    {
        public static void AddNewProjectsEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(module.RootPath, GetProjectSummariesForDateRangeAsync)
                .WithName("GetProjectsForDay")
                .WithSummary("Gets newly signed projects and proposals")
                .WithDescription("Retrieves a list of projects and proposals signed within the specified date range. The date range cannot exceed 100 days.")
                .AddOpenApiOperationTransformer((operation, context, ct) =>
                {
                    operation.Parameters?[0].Description = "Start date as Unix timestamp in milliseconds";
                    operation.Parameters?[1].Description = "End date as Unix timestamp in milliseconds";
                    operation.Parameters?[2].Description = "Timezone offset in hours (default: -5.0 for EST)";

                    return Task.CompletedTask;
                })
                .Produces<List<ProjectSummary>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/org-codes-flattened"), GetOrgCodesFlattenedAsync)
                .WithName("GetOrgCodesFlattned")
                .WithSummary("Gets the flattened organizational codes from Vision.")
                .WithDescription("Retrieves the flattened organizational codes.")
                .Produces<List<FlattenedOrgCode>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status500InternalServerError);

            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/org-codes-hierarchy"), GetOrgCodesHierarchyAsync)
                .WithName("GetOrgCodesHierarchy")
                .WithSummary("Gets the org code hierarchy from Vision.")
                .Produces<List<OrgCodeNode>>(StatusCodes.Status200OK)
                .Produces<string>(StatusCodes.Status400BadRequest)
                .Produces<string>(StatusCodes.Status500InternalServerError);
        }

        public static async Task<IResult> GetProjectSummariesForDateRangeAsync(HttpContext httpContext, [FromQuery] long startDate, [FromQuery] long endDate, [FromQuery] double? offset, INewProjectsVisionService visionService)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Error.Validation("Unable to determine current user").ToProblemResult();
            }

            var defaultOffset = -5.0;
            var timezoneOffset = TimeSpan.FromHours(offset ?? defaultOffset);
            var startDateTimeOffset = DateTimeOffset.FromUnixTimeMilliseconds(startDate);
            var endDateTimeOffset = DateTimeOffset.FromUnixTimeMilliseconds(endDate);

            var startDateTimeWithOffset = startDateTimeOffset.ToOffset(timezoneOffset);
            var endDateTimeWithOffset = endDateTimeOffset.ToOffset(timezoneOffset);

            var totalDays = (endDateTimeWithOffset.Date - startDateTimeWithOffset.Date).TotalDays;

            if (totalDays > 100)
                return Error.Validation("Date range cannot exceed 100 days").ToProblemResult();

            var projectSummariesResult = await visionService.GetProjectSummariesForDateRangeAsync(
                DateOnly.FromDateTime(startDateTimeWithOffset.DateTime),
                DateOnly.FromDateTime(endDateTimeWithOffset.DateTime)
            );

            if (projectSummariesResult.IsFailure)
                return projectSummariesResult.Error.ToProblemResult();

            var flattenedOrgCodesResult = await visionService.GetFlattenedOrgCodesAsync();
            if (flattenedOrgCodesResult.IsFailure)
                return flattenedOrgCodesResult.Error.ToProblemResult();

            var projectSummaries = projectSummariesResult.Value;
            var flattenedOrgCodes = flattenedOrgCodesResult.Value;
            var results = new List<ProjectSummaryWithProfitCenter>();

            foreach (var summary in projectSummaries)
            {
                var profitCenterCodes = summary.ProfitCenter.Split('.');

                var result = new ProjectSummaryWithProfitCenter
                {
                    ProfitCenter = summary.ProfitCenter,
                    ProjectManager = summary.ProjectManager,
                    Contact = summary.Contact,
                    Client = summary.Client,
                    Project = summary.Project,
                    ProjectName = summary.ProjectName,
                    Location = summary.Location,
                    Contract = summary.Contract,
                    Description = summary.Description,
                    StageDate = summary.StageDate,
                    ChargeType = summary.ChargeType,
                    SeniorVP = summary.SeniorVP == ", " ? "" : summary.SeniorVP,
                    RegionalVP = summary.RegionalVP == ", " ? "" : summary.RegionalVP,
                    SeniorDirector = summary.SeniorDirector == ", " ? "" : summary.SeniorDirector,
                    Director = summary.Director == ", " ? "" : summary.Director,
                    Level1 = string.Empty,
                    Level1Label = string.Empty,
                    Level1Code = string.Empty,
                    Level2 = string.Empty,
                    Level2Label = string.Empty,
                    Level2Code = string.Empty,
                    Level3 = string.Empty,
                    Level3Label = string.Empty,
                    Level3Code = string.Empty,
                    Level4 = string.Empty,
                    Level4Label = string.Empty,
                    Level4Code = string.Empty,
                    Level5 = string.Empty,
                    Level5Label = string.Empty,
                    Level5Code = string.Empty
                };

                for (int i = 0; i < profitCenterCodes.Length && i < 5; i++)
                {
                    var codeAtLevel = string.Join('.', profitCenterCodes.Take(i + 1));
                    var orgAtLevel = flattenedOrgCodes.FirstOrDefault(x => x.FullCode == codeAtLevel && x.Level == i + 1);

                    if (orgAtLevel != null)
                    {
                        switch (i)
                        {
                            case 0:
                                result.Level1 = orgAtLevel.Name;
                                result.Level1Label = orgAtLevel.LevelLabel;
                                result.Level1Code = orgAtLevel.Code;
                                break;
                            case 1:
                                result.Level2 = orgAtLevel.Name;
                                result.Level2Label = orgAtLevel.LevelLabel;
                                result.Level2Code = orgAtLevel.Code;
                                break;
                            case 2:
                                result.Level3 = orgAtLevel.Name;
                                result.Level3Label = orgAtLevel.LevelLabel;
                                result.Level3Code = orgAtLevel.Code;
                                break;
                            case 3:
                                result.Level4 = orgAtLevel.Name;
                                result.Level4Label = orgAtLevel.LevelLabel;
                                result.Level4Code = orgAtLevel.Code;
                                break;
                            case 4:
                                result.Level5 = orgAtLevel.Name;
                                result.Level5Label = orgAtLevel.LevelLabel;
                                result.Level5Code = orgAtLevel.Code;
                                break;
                        }
                    }
                }

                results.Add(result);
            }

            return Results.Ok(results);
        }

        public static async Task<IResult> GetOrgCodesFlattenedAsync(HttpContext httpContext, INewProjectsVisionService visionService)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Error.Validation("Unable to determine current user").ToProblemResult();
            }

            var result = await visionService.GetFlattenedOrgCodesAsync();

            return result.Match(
                onSuccess: orgCodes => Results.Ok(orgCodes),
                onFailure: error => error.ToProblemResult());
        }

        public static async Task<IResult> GetOrgCodesHierarchyAsync(HttpContext httpContext, INewProjectsVisionService visionService)
        {
            if (httpContext.User is null || httpContext.User.Identity is null || string.IsNullOrWhiteSpace(httpContext.User.Identity.Name))
            {
                return Error.Validation("Unable to determine current user").ToProblemResult();
            }

            var flattenedOrgCodesResult = await visionService.GetFlattenedOrgCodesAsync();
            if (flattenedOrgCodesResult.IsFailure)
                return flattenedOrgCodesResult.Error.ToProblemResult();

            var hierarchyResult = visionService.CreateHierarchy(flattenedOrgCodesResult.Value);

            return hierarchyResult.Match(
                onSuccess: hierarchy => Results.Ok(hierarchy),
                onFailure: error => error.ToProblemResult());
        }
    }
}
