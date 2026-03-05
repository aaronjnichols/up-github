using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.WebApi.ExtensionMethods;

public static class ResultExtensions
{
    public static IResult ToResult<T>(this Result<T> result)
    {
        if (result.IsSuccess)
            return Results.Ok(result.Value);

        return result.Error.Code switch
        {
            "Validation" => Results.BadRequest(result.Error.Description),
            "NotFound" => Results.NotFound(result.Error.Description),
            "Conflict" => Results.Conflict(result.Error.Description),
            "Unauthorized" => Results.Unauthorized(),
            "Forbidden" => Results.Forbid(),
            _ => Results.Problem(result.Error.Description, statusCode: 500)
        };
    }

    public static IResult ToResult(this Result result)
    {
        if (result.IsSuccess)
            return Results.NoContent();

        return result.Error.Code switch
        {
            "Validation" => Results.BadRequest(result.Error.Description),
            "NotFound" => Results.NotFound(result.Error.Description),
            "Conflict" => Results.Conflict(result.Error.Description),
            "Unauthorized" => Results.Unauthorized(),
            "Forbidden" => Results.Forbid(),
            _ => Results.Problem(result.Error.Description, statusCode: 500)
        };
    }
}

