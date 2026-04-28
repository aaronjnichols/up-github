using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Security;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence;

public static class DueDiligenceReportPromptProfileEndpoints
{
    public static void AddDueDiligenceReportPromptProfileEndpoints(this WebApplication app, IModule module)
    {
        var path = UrlExtensions.CombineUrlPath(module.RootPath, "reportpromptprofiles");

        app.MapGet(UrlExtensions.CombineUrlPath(path, "active"), GetActiveAsync)
            .WithName("GetActiveDueDiligenceReportPromptProfiles")
            .WithTags("Due Diligence")
            .Produces<IEnumerable<DueDiligenceReportPromptProfileSummaryViewModel>>(StatusCodes.Status200OK)
            .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceUserVerification);

        var group = app.MapGroup(path)
            .WithTags("Due Diligence")
            .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceAdminVerification);

        group.MapGet("", GetAllAsync)
            .WithName("GetDueDiligenceReportPromptProfiles")
            .Produces<IEnumerable<DueDiligenceReportPromptProfileViewModel>>(StatusCodes.Status200OK);

        group.MapPost("", CreateProfileAsync)
            .WithName("CreateDueDiligenceReportPromptProfile")
            .Produces<DueDiligenceReportPromptProfileViewModel>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status409Conflict)
            .Accepts<DueDiligenceReportPromptProfileSubmission>("application/json");

        group.MapPut("{id:int}", UpdateProfileAsync)
            .WithName("UpdateDueDiligenceReportPromptProfile")
            .Produces<DueDiligenceReportPromptProfileViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Accepts<DueDiligenceReportPromptProfileSubmission>("application/json");

        group.MapGet("{id:int}/prompts", GetLatestPromptsAsync)
            .WithName("GetDueDiligenceReportPromptProfilePrompts")
            .Produces<IEnumerable<DueDiligencePromptViewModel>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("{id:int}/prompts", CreatePromptAsync)
            .WithName("CreateDueDiligenceReportPromptProfilePrompt")
            .Produces<DueDiligencePromptViewModel>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Accepts<DueDiligencePromptCreateRequest>("application/json");
    }

    public static async Task<IResult> GetActiveAsync(
        IDueDiligenceReportPromptProfilesService service,
        HttpRequest request)
    {
        var results = await service.GetActiveSummariesAsync(request.HttpContext.RequestAborted);
        return Results.Ok(results);
    }

    public static async Task<IResult> GetAllAsync(
        IDueDiligenceReportPromptProfilesService service,
        HttpRequest request)
    {
        var results = await service.GetAllAsync(request.HttpContext.RequestAborted);
        return Results.Ok(results);
    }

    public static async Task<IResult> CreateProfileAsync(
        [FromBody] DueDiligenceReportPromptProfileSubmission submission,
        IDueDiligenceReportPromptProfilesService service,
        HttpRequest request)
    {
        var result = await service.CreateProfileAsync(submission, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Created($"/duediligence/reportpromptprofiles/{result.Value.Id}", result.Value)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> UpdateProfileAsync(
        int id,
        [FromBody] DueDiligenceReportPromptProfileSubmission submission,
        IDueDiligenceReportPromptProfilesService service,
        HttpRequest request)
    {
        var result = await service.UpdateProfileAsync(id, submission, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> GetLatestPromptsAsync(
        int id,
        IDueDiligenceReportPromptProfilesService service,
        HttpRequest request)
    {
        var result = await service.GetLatestPromptsAsync(id, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> CreatePromptAsync(
        int id,
        [FromBody] DueDiligencePromptCreateRequest createRequest,
        IDueDiligenceReportPromptProfilesService service,
        HttpRequest request)
    {
        var result = await service.CreatePromptAsync(id, createRequest, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Created($"/duediligence/reportpromptprofiles/{id}/prompts/{result.Value.Id}", result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(Error error)
        => error.Code switch
        {
            "Validation" => error.ToProblemResult(StatusCodes.Status400BadRequest),
            "Conflict" => error.ToProblemResult(StatusCodes.Status409Conflict),
            "NotFound" => error.ToProblemResult(StatusCodes.Status404NotFound),
            _ => error.ToProblemResult()
        };
}
