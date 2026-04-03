using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Security;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Services;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch;

public static class TitleResearchPromptEndpoints
{
    public static void AddTitleResearchPromptEndpoints(this WebApplication app, IModule module)
    {
        var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "prompts"))
            .WithTags("Title Research")
            .RequireAuthorization(TitleResearchAuthorizationPolicies.TitleResearchAdmin);

        group.MapGet("", GetLatestAsync)
            .WithName("GetTitleResearchPrompts")
            .Produces<IEnumerable<TitleResearchPromptViewModel>>(StatusCodes.Status200OK);

        group.MapPost("", CreateAsync)
            .WithName("CreateTitleResearchPrompt")
            .Produces<TitleResearchPromptViewModel>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest);
    }

    public static async Task<IResult> GetLatestAsync(ITitleResearchPromptsService service, HttpRequest request)
    {
        var results = await service.GetLatestByTypeAsync(request.HttpContext.RequestAborted);
        return Results.Ok(results);
    }

    public static async Task<IResult> CreateAsync(
        TitleResearchPromptCreateRequest createRequest,
        ITitleResearchPromptsService service,
        HttpRequest request)
    {
        var result = await service.CreateAsync(createRequest, request.HttpContext.RequestAborted);

        return result.IsSuccess
            ? Results.Created($"/titleresearch/prompts/{result.Value.Id}", result.Value)
            : ToErrorResult(result.Error);
    }

    private static IResult ToErrorResult(Error error)
        => error.Code switch
        {
            "Validation" => error.ToProblemResult(StatusCodes.Status400BadRequest),
            _ => error.ToProblemResult()
        };
}
