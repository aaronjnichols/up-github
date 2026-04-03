using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Security;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Services;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch;

public static class TitleResearchRequestEndpoints
{
    public static void AddTitleResearchRequestEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "requests"))
            .WithTags("Title Research")
            .RequireAuthorization(TitleResearchAuthorizationPolicies.TitleResearchUser);

        group.MapPost("", CreateAsync)
            .WithName("CreateTitleResearchRequest")
            .Produces<TitleResearchRequestViewModel>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Accepts<TitleResearchRequestSubmission>("multipart/form-data");

        group.MapGet("", GetAllAsync)
            .WithName("GetTitleResearchRequests")
            .Produces<IEnumerable<TitleResearchRequestSummaryViewModel>>(StatusCodes.Status200OK);

        group.MapGet("/{requestId:int}", GetByIdAsync)
            .WithName("GetTitleResearchRequestById")
            .Produces<TitleResearchRequestViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{requestId:int}/retry", RetryFailedStatusesAsync)
            .WithName("RetryTitleResearchRequest")
            .Produces<TitleResearchRequestViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{requestId:int}/sets/{requestSetId:int}/files/{fileId:int}/retry", RetryFailedFileAsync)
            .WithName("RetryTitleResearchFile")
            .Produces<TitleResearchRequestViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{requestId:int}/runbook", DownloadRequestRunbookAsync)
            .WithName("DownloadTitleResearchRequestRunbook")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{requestId:int}/sets/{requestSetId:int}/runbook", DownloadSetRunbookAsync)
            .WithName("DownloadTitleResearchSetRunbook")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{requestId:int}/sets/{requestSetId:int}/files/{fileId:int}/review", GetFileReviewAsync)
            .WithName("GetTitleResearchFileReview")
            .Produces<TitleResearchFileReviewViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPut("/{requestId:int}/sets/{requestSetId:int}/files/{fileId:int}/review", SaveFileReviewAsync)
            .WithName("SaveTitleResearchFileReview")
            .Produces<TitleResearchFileReviewViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{requestId:int}/sets/{requestSetId:int}/files/{fileId:int}/review/complete", CompleteFileReviewAsync)
            .WithName("CompleteTitleResearchFileReview")
            .Produces<TitleResearchFileReviewViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{requestId:int}/files/{fileId:int}/download", DownloadAsync)
            .WithName("DownloadTitleResearchFile")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);
    }

    public static async Task<IResult> CreateAsync(HttpRequest request, ITitleResearchRequestsService service)
    {
        if (!request.HasFormContentType)
        {
            return Error.Validation("Content type must be multipart/form-data.").ToProblemResult();
        }

        var form = await request.ReadFormAsync();
        var requestJson = form["request"].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(requestJson))
        {
            return Error.Validation("Request metadata was not provided.").ToProblemResult();
        }

        TitleResearchRequestSubmission? submission;
        try
        {
            submission = JsonSerializer.Deserialize<TitleResearchRequestSubmission>(
                requestJson,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            return Error.Validation("Request metadata is not valid JSON.").ToProblemResult();
        }

        if (submission is null)
        {
            return Error.Validation("Request metadata is required.").ToProblemResult();
        }

        var uploadedFileGroups = form.Files
            .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var duplicateFileKeys = uploadedFileGroups
            .Where(x => x.Count() > 1)
            .Select(x => x.Key)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (duplicateFileKeys.Count > 0)
        {
            return Error.Validation($"Duplicate multipart file keys were provided: {string.Join(", ", duplicateFileKeys)}.").ToProblemResult();
        }

        var uploadedFiles = uploadedFileGroups
            .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

        var createResult = await service.CreateAsync(submission, uploadedFiles, request.HttpContext.RequestAborted);

        return createResult.IsSuccess
            ? Results.Created($"/titleresearch/requests/{createResult.Value.Id}", createResult.Value)
            : ToErrorResult(createResult.Error);
    }

    public static async Task<IResult> GetAllAsync(
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var results = await service.GetVisibleSummariesAsync(currentUser, isAdmin, request.HttpContext.RequestAborted);
        return Results.Ok(results);
    }

    public static async Task<IResult> GetByIdAsync(
        int requestId,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.GetVisibleByIdAsync(requestId, currentUser, isAdmin, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : Results.NotFound();
    }

    public static async Task<IResult> RetryFailedStatusesAsync(
        int requestId,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.RetryFailedStatusesAsync(requestId, currentUser, isAdmin, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> RetryFailedFileAsync(
        int requestId,
        int requestSetId,
        int fileId,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.RetryFailedFileAsync(
            requestId,
            requestSetId,
            fileId,
            currentUser,
            isAdmin,
            request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> DownloadAsync(
        int requestId,
        int fileId,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.GetDownloadAsync(requestId, fileId, currentUser, isAdmin, request.HttpContext.RequestAborted);

        if (result.IsFailure)
        {
            return Results.NotFound();
        }

        return Results.File(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    public static async Task<IResult> DownloadRequestRunbookAsync(
        int requestId,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.GetRequestRunbookAsync(requestId, currentUser, isAdmin, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.File(result.Value.Content, result.Value.ContentType, result.Value.FileName)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> DownloadSetRunbookAsync(
        int requestId,
        int requestSetId,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.GetSetRunbookAsync(requestId, requestSetId, currentUser, isAdmin, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.File(result.Value.Content, result.Value.ContentType, result.Value.FileName)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> GetFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.GetFileReviewAsync(requestId, requestSetId, fileId, currentUser, isAdmin, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> SaveFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        [FromBody] TitleResearchFileReviewUpdateRequest saveRequest,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.SaveFileReviewAsync(
            requestId,
            requestSetId,
            fileId,
            saveRequest,
            currentUser,
            isAdmin,
            request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    public static async Task<IResult> CompleteFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        ITitleResearchRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await IsAdminAsync(currentUser, claimsService);
        var result = await service.CompleteFileReviewAsync(
            requestId,
            requestSetId,
            fileId,
            currentUser,
            isAdmin,
            request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Ok(result.Value)
            : ToErrorResult(result.Error);
    }

    private static async Task<bool> IsAdminAsync(string currentUser, IClaimsService claimsService)
        => await claimsService.HasClaimAsync(currentUser, ModuleRoleType.Admin.ToClaimName("TitleResearch"));

    private static IResult ToErrorResult(Error error)
        => error.Code switch
        {
            "NotFound" => error.ToProblemResult(StatusCodes.Status404NotFound),
            "Validation" => error.ToProblemResult(StatusCodes.Status400BadRequest),
            "Conflict" => error.ToProblemResult(StatusCodes.Status409Conflict),
            "Unauthorized" => error.ToProblemResult(StatusCodes.Status401Unauthorized),
            "Forbidden" => error.ToProblemResult(StatusCodes.Status403Forbidden),
            _ => error.ToProblemResult()
        };
}
