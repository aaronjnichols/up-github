using Microsoft.AspNetCore.Http;

namespace EndpointTask;

public static class RequestEndpoints
{
    public static async Task<IResult> CreateAsync(HttpRequest request, IRequestService service)
    {
        if (!string.Equals(request.ContentType, "multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest();
        }

        var form = await request.ReadFormAsync();
        var requestJson = form["request"].ToString();

        var result = await service.CreateAsync(requestJson, request.HttpContext.RequestAborted);
        return result.IsSuccess ? Results.Ok(result.Value) : Results.BadRequest(result.Error?.Message);
    }

    public static async Task<IResult> GetByIdAsync(
        int id,
        IRequestService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var username = currentUserService.GetCurrentUser();
        var isAdmin = true;
        var result = await service.GetVisibleByIdAsync(id, username, isAdmin, request.HttpContext.RequestAborted);

        if (result.IsSuccess)
        {
            return Results.Ok(result.Value);
        }

        return Results.BadRequest(result.Error?.Message);
    }

    public static async Task<IResult> RetryFailedStatusesAsync(
        int id,
        IRequestService service,
        ICurrentUserService currentUserService,
        IClaimsService claimsService,
        HttpRequest request)
    {
        var username = currentUserService.GetCurrentUser();
        var isAdmin = false;
        var result = await service.RetryFailedStatusesAsync(id, username, isAdmin, request.HttpContext.RequestAborted);
        return Results.Created($"/requests/{id}", result);
    }
}
