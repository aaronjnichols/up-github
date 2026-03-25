using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Security;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence;

public static class DueDiligenceViewerEndpoints
{
    public static void AddDueDiligenceViewerEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "reportrequests"))
            .WithTags("Due Diligence")
            .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceUserVerification);

        group.MapGet("/{id:int}/viewer", GetViewerAsync)
            .WithName("GetDueDiligenceViewer")
            .Produces<DueDiligenceViewerResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{id:int}/viewer/files/{**relativePath}", GetViewerFileAsync)
            .WithName("GetDueDiligenceViewerFile")
            .Produces(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{id:int}/chat", ChatAsync)
            .WithName("ChatWithDueDiligenceResults")
            .Produces<DueDiligenceChatResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound)
            .Accepts<DueDiligenceChatRequest>("application/json");
    }

    private static async Task<IResult> GetViewerAsync(
        int id,
        IDueDiligenceReportRequestsService reportRequestsService,
        IDueDiligenceViewerArtifactsService viewerArtifactsService,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        CancellationToken cancellationToken)
    {
        var request = await GetAccessibleRequestAsync(
            id,
            reportRequestsService,
            currentUserService,
            claimsService);

        if (request is null)
        {
            return Results.NotFound();
        }

        var viewerPackage = await viewerArtifactsService.GetViewerPackageAsync(request, cancellationToken);

        return Results.Ok(new DueDiligenceViewerResponse
        {
            Request = DueDiligenceMappings.ToViewModel(request),
            RequestStatus = request.Status,
            AnalysisResults = viewerPackage.AnalysisResults,
            LayerCatalog = viewerPackage.Layers.ToArray(),
            ArtifactDownloads = viewerPackage.Artifacts.ToArray(),
            ChatEnabled = viewerPackage.ChatEnabled,
            Warnings = viewerPackage.Warnings.ToArray()
        });
    }

    private static async Task<IResult> GetViewerFileAsync(
        int id,
        string relativePath,
        IDueDiligenceReportRequestsService reportRequestsService,
        IDueDiligenceViewerArtifactsService viewerArtifactsService,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        CancellationToken cancellationToken)
    {
        var request = await GetAccessibleRequestAsync(
            id,
            reportRequestsService,
            currentUserService,
            claimsService);

        if (request is null)
        {
            return Results.NotFound();
        }

        var fileResult = await viewerArtifactsService.GetFileAsync(request, relativePath, cancellationToken);

        if (fileResult is null)
        {
            return Results.NotFound();
        }

        return Results.File(fileResult.Content, fileResult.ContentType, fileResult.FileName, enableRangeProcessing: true);
    }

    private static async Task<IResult> ChatAsync(
        int id,
        [FromBody] DueDiligenceChatRequest request,
        IDueDiligenceReportRequestsService reportRequestsService,
        IDueDiligenceViewerArtifactsService viewerArtifactsService,
        IDueDiligenceChatService chatService,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        CancellationToken cancellationToken)
    {
        var reportRequest = await GetAccessibleRequestAsync(
            id,
            reportRequestsService,
            currentUserService,
            claimsService);

        if (reportRequest is null)
        {
            return Results.NotFound();
        }

        var viewerPackage = await viewerArtifactsService.GetViewerPackageAsync(reportRequest, cancellationToken);

        try
        {
            var response = await chatService.ChatAsync(request, viewerPackage.AnalysisResults, cancellationToken);
            return Results.Ok(response);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Results.BadRequest(new { ex.Message });
        }
    }

    private static async Task<DueDiligenceReportRequest?> GetAccessibleRequestAsync(
        int id,
        IDueDiligenceReportRequestsService reportRequestsService,
        ICurrentUserService currentUserService,
        IClaimsService claimsService)
    {
        var currentUser = currentUserService.GetCurrentUser();
        var isAdmin = await claimsService.HasClaimAsync(currentUser, "DUEDILIGENCE_ADMIN");
        return await reportRequestsService.GetVisibleByIdAsync(id, currentUser, isAdmin);
    }
}
