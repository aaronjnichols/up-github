using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.Support.Services;

namespace UnifiedPlatform.WebApi.Modules.Support.Endpoints;

public static class SupportArticleEndpoints
{
    public static void Map(WebApplication app, string rootPath)
    {
        var path = UrlExtensions.CombineUrlPath(rootPath, "articles");

        app.MapGet(path, GetPublishedAsync)
            .WithName("GetPublishedArticles");


        app.MapGet(UrlExtensions.CombineUrlPath(path, "slug/{slug}"), GetBySlugAsync)
            .WithName("GetArticleBySlug");

        app.MapGet(UrlExtensions.CombineUrlPath(path, "all"), GetAllAsync)
            .WithName("GetAllArticles")
            .RequireAuthorization("SupportModuleAdminOnly");

        app.MapGet(UrlExtensions.CombineUrlPath(path, "{id:int}"), GetByIdAsync)
            .WithName("GetArticleById")
            .RequireAuthorization("SupportModuleAdminOnly");

        app.MapPost(path, CreateAsync)
            .WithName("CreateArticle")
            .RequireAuthorization("SupportModuleAdminOnly");

        app.MapPut(UrlExtensions.CombineUrlPath(path, "{id:int}"), UpdateAsync)
            .WithName("UpdateArticle")
            .RequireAuthorization("SupportModuleAdminOnly");

        app.MapDelete(UrlExtensions.CombineUrlPath(path, "{id:int}"), DeleteAsync)
            .WithName("DeleteArticle")
            .RequireAuthorization("SupportModuleAdminOnly");
    }

    private static async Task<IResult> GetPublishedAsync(ISupportArticleService service)
    {
        var result = await service.GetPublishedAsync();
        return result.ToResult();
    }


    private static async Task<IResult> GetBySlugAsync(string slug, ISupportArticleService service)
    {
        var result = await service.GetBySlugAsync(slug);
        return result.ToResult();
    }

    private static async Task<IResult> GetAllAsync(ISupportArticleService service)
    {
        var result = await service.GetAllAsync();
        return result.ToResult();
    }

    private static async Task<IResult> GetByIdAsync(int id, ISupportArticleService service)
    {
        var result = await service.GetByIdAsync(id);
        return result.ToResult();
    }

    private static async Task<IResult> CreateAsync(
        ViewModels.SupportArticleCreateRequest request,
        ISupportArticleService service)
    {
        var result = await service.CreateAsync(request);
        return result.ToResult();
    }

    private static async Task<IResult> UpdateAsync(
        int id,
        ViewModels.SupportArticleUpdateRequest request,
        ISupportArticleService service)
    {
        var result = await service.UpdateAsync(id, request);
        return result.ToResult();
    }

    private static async Task<IResult> DeleteAsync(int id, ISupportArticleService service)
    {
        var result = await service.DeleteAsync(id);
        return result.ToResult();
    }
}
