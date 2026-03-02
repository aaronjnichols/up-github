using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.Support.Services;
using UnifiedPlatform.WebApi.Modules.Support.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Support.Endpoints;

public static class ErrorCodeMappingEndpoints
{
    public static void Map(WebApplication app, string rootPath)
    {
        var path = UrlExtensions.CombineUrlPath(rootPath, "error-codes");

        app.MapGet(path, GetAllMappingsAsync)
            .WithName("GetAllMappings")
            .RequireAuthorization("SupportModuleAdminOnly");

        app.MapPost(path, CreateMappingAsync)
            .WithName("CreateMapping")
            .RequireAuthorization("SupportModuleAdminOnly");

        app.MapPut(UrlExtensions.CombineUrlPath(path, "{id:int}"), UpdateMappingAsync)
            .WithName("UpdateMapping")
            .RequireAuthorization("SupportModuleAdminOnly");

        app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id:int}"), DeleteMappingAsync)
            .WithName("DeleteMapping")
            .RequireAuthorization("SupportModuleAdminOnly");
    }

    private static async Task<IResult> GetAllMappingsAsync(
        IErrorCodeLookupService service,
        bool includeInactive = true)
    {
        var result = await service.GetAllMappingsAsync(includeInactive);
        return result.ToResult();
    }

    private static async Task<IResult> CreateMappingAsync(
        ErrorCodeMappingCreateRequest request,
        IErrorCodeLookupService service)
    {
        var result = await service.CreateMappingAsync(request);
        return result.ToResult();
    }

    private static async Task<IResult> UpdateMappingAsync(
        int id,
        ErrorCodeMappingUpdateRequest request,
        IErrorCodeLookupService service)
    {
        var result = await service.UpdateMappingAsync(id, request);
        return result.ToResult();
    }

    private static async Task<IResult> DeleteMappingAsync(int id, IErrorCodeLookupService service)
    {
        var result = await service.DeleteMappingAsync(id);
        return result.ToResult();
    }
}
