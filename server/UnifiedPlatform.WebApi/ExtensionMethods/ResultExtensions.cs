using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.WebApi.ExtensionMethods;

public static class ResultExtensions
{
    private static readonly IReadOnlyDictionary<string, int> ErrorStatusCodes = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
    {
        ["Validation"] = StatusCodes.Status400BadRequest,
        ["NotFound"] = StatusCodes.Status404NotFound,
        ["Conflict"] = StatusCodes.Status409Conflict,
        ["Unauthorized"] = StatusCodes.Status401Unauthorized,
        ["Forbidden"] = StatusCodes.Status403Forbidden,
        ["Internal"] = StatusCodes.Status500InternalServerError
    };

    public static IResult ToResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
            return Results.Ok(result.Value);

        return result.Error.ToProblemResult();
    }

    public static IResult ToResult(this Result result)
    {
        if (result.IsSuccess)
            return Results.NoContent();

        return result.Error.ToProblemResult();
    }

    public static IResult ToProblemResult(this Error error, int? statusCode = null)
    {
        var resolvedStatusCode = statusCode
            ?? ErrorStatusCodes.GetValueOrDefault(error.Code, StatusCodes.Status500InternalServerError);

        if (resolvedStatusCode == StatusCodes.Status401Unauthorized)
            return Results.Unauthorized();

        if (resolvedStatusCode == StatusCodes.Status403Forbidden)
            return Results.Forbid();

        return Results.Problem(
            detail: error.Description,
            statusCode: resolvedStatusCode,
            title: error.Code,
            extensions: new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
            {
                ["errorCode"] = error.Code
            });
    }
}

