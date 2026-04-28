using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Security;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence;

public static class DueDiligenceReportRequestsEndpoints
{
    public static void AddDueDiligenceReportRequestsEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "reportrequests"))
            .WithTags("Due Diligence")
            .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceUserVerification);

        group.MapGet("", GetAllAsync)
            .WithName("GetAllDueDiligenceReportRequests")
            .Produces<IEnumerable<DueDiligenceReportRequestViewModel>>(StatusCodes.Status200OK);

        group.MapGet("/{id:int}", GetByIdAsync)
            .WithName("GetDueDiligenceReportRequestById")
            .Produces<DueDiligenceReportRequestViewModel>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .WithName("CreateDueDiligenceReportRequest")
            .Produces<DueDiligenceReportRequestViewModel>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Accepts<DueDiligenceReportRequestSubmission>("application/json");
    }

    public static async Task<IResult> GetAllAsync(
        IDueDiligenceReportRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var recentFromUtc = DateTimeOffset.UtcNow.AddMonths(-1).ToUnixTimeMilliseconds();
        var isAdmin = await claimsService.HasClaimAsync(currentUser, "DUEDILIGENCE_ADMIN");
        var requests = isAdmin
            ? await service.GetRecentAsync(recentFromUtc)
            : await service.GetRecentAsync(recentFromUtc, currentUser);

        return Results.Ok(requests.Select(ToViewModel));
    }

    public static async Task<IResult> GetByIdAsync(
        int id,
        IDueDiligenceReportRequestsService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService
    )
    {
        var item = await service.GetByIdAsync(id);

        if (item is null)
            return Results.NotFound();

        var currentUser = currentUserService.GetCurrentUser();
        var hasAccess = false;

        if (currentUser == item.CreatedBy)
            hasAccess = true;

        if (!hasAccess)
        {
            var isAdmin = await claimsService.HasClaimAsync(currentUser, "DUEDILIGENCE_ADMIN");

            if (isAdmin)
                hasAccess = true;
        }

        if (!hasAccess)
            return Results.NotFound();

        return Results.Ok(ToViewModel(item));
    }

    public static async Task<IResult> CreateAsync(
        [FromBody] DueDiligenceReportRequestSubmission submission,
        IDueDiligenceReportRequestsService service)
    {
        try
        {
            var created = await service.CreateAsync(submission);
            return Results.Created($"/duediligence/reportrequests/{created.Id}", ToViewModel(created));
        }
        catch (ArgumentException ex)
        {
            return Error.Validation(ex.Message).ToProblemResult();
        }
    }

    private static DueDiligenceReportRequestViewModel ToViewModel(DueDiligenceReportRequest item)
        => new()
        {
            Id = item.Id,
            Files = item.DueDiligenceReportRequestFiles.Select(f => new DueDiligenceReportRequestFileViewModel
            {
                Id = f.Id,
                FileName = f.FileName,
                FileType = f.FileType,
                FileSize = f.FileSize,
                FileUrl = f.FileUrl
            }).ToList(),
            ProjectName = item.ProjectName,
            ProjectNumber = item.ProjectNumber,
            CompanyName = item.CompanyName,
            DrawnBy = item.DrawnBy,
            LogoUrl = item.LogoUrl,
            MapScale = item.MapScale,
            IncludeReport = item.IncludeReport,
            PromptProfileId = item.PromptProfileId,
            PromptProfileCode = item.PromptProfile?.Code,
            PromptProfileName = item.PromptProfile?.Name,
            CreatedUtc = item.CreatedUtc,
            CreatedBy = item.CreatedBy,
            ModifiedUtc = item.ModifiedUtc,
            ModifiedBy = item.ModifiedBy,
            ProcessingStartedUtc = item.ProcessingStartedUtc,
            ProcessingCompletedUtc = item.ProcessingCompletedUtc,
            Status = item.Status
        };
}
