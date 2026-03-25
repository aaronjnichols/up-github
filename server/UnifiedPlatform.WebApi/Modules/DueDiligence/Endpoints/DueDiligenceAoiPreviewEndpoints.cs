using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Security;
using UnifiedPlatform.WebApi.Modules.DueDiligence.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence;

public static class DueDiligenceAoiPreviewEndpoints
{
    public static void AddDueDiligenceAoiPreviewEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "aoi"))
            .WithTags("Due Diligence")
            .RequireAuthorization(DueDiligenceAuthorizationPolicies.DueDiligenceUserVerification);

        group.MapPost("/preview", PreviewAsync)
            .WithName("PreviewDueDiligenceAoi")
            .Produces<DueDiligenceAoiPreviewResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Accepts<DueDiligenceAoiPreviewRequest>("application/json");
    }

    private static async Task<IResult> PreviewAsync(
        [FromBody] DueDiligenceAoiPreviewRequest request,
        IDueDiligenceAoiPreviewService previewService,
        CancellationToken cancellationToken)
    {
        try
        {
            var preview = await previewService.PreviewAsync(request, cancellationToken);
            return Results.Ok(preview);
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
}
