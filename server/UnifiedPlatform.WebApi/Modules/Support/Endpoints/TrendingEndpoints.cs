using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.Support.Services;

namespace UnifiedPlatform.WebApi.Modules.Support.Endpoints;

public static class TrendingEndpoints
{
    public static void Map(WebApplication app, string rootPath)
    {
        var path = UrlExtensions.CombineUrlPath(rootPath, "trending");

        app.MapGet(path, GetTrendingAsync)
            .WithName("GetTrending");

        app.MapGet(UrlExtensions.CombineUrlPath(path, "recent-errors/app-insights"), GetRecentApplicationInsightsErrorsAsync)
            .WithName("GetRecentApplicationInsightsErrors")
            .RequireAuthorization("SupportModuleUser");

        app.MapGet(UrlExtensions.CombineUrlPath(path, "recent-events/page-usage"), GetRecentPageUsageEventsAsync)
            .WithName("GetRecentPageUsageEvents")
            .RequireAuthorization("SupportModuleUser");

        app.MapGet(UrlExtensions.CombineUrlPath(path, "recent/diagnostics"), GetRecentDiagnosticsAsync)
            .WithName("GetRecentDiagnostics")
            .RequireAuthorization("SupportModuleUser");

        app.MapGet(UrlExtensions.CombineUrlPath(path, "recent-errors/breaking-logs"), GetRecentBreakingLogsAsync)
            .WithName("GetRecentBreakingLogs")
            .RequireAuthorization("SupportModuleUser");

        app.MapPost(UrlExtensions.CombineUrlPath(path, "analyze"), TriggerAnalysisAsync)
            .WithName("TriggerTrendingAnalysis")
            .WithDescription("Queries Application Insights for the top 10 errors from the last 7 days and creates new trending snapshots.")
            .RequireAuthorization("SupportModuleUser");
    }

    private static async Task<IResult> GetTrendingAsync(ITrendingService service)
    {
        var result = await service.GetTrendingAsync();
        return result.ToResult();
    }

    private static async Task<IResult> GetRecentApplicationInsightsErrorsAsync(ITrendingService service)
    {
        var result = await service.GetMostRecentApplicationInsightsErrorsAsync();
        return result.ToResult();
    }

    private static async Task<IResult> GetRecentPageUsageEventsAsync(ITrendingService service)
    {
        var result = await service.GetMostRecentPageUsageEventsAsync();
        return result.ToResult();
    }

    private static async Task<IResult> GetRecentDiagnosticsAsync(ITrendingService service)
    {
        var result = await service.GetMostRecentDiagnosticsAsync();
        return result.ToResult();
    }

    private static async Task<IResult> GetRecentBreakingLogsAsync(ITrendingService service)
    {
        var result = await service.GetMostRecentBreakingLogsAsync();
        return result.ToResult();
    }

    private static async Task<IResult> TriggerAnalysisAsync(ITrendingAnalysisService service)
    {
        var result = await service.AnalyzeTrendingIssuesAsync();

        if (result == null)
            return Error.Internal("Trending analysis failed. Check logs for details.").ToProblemResult();

        return Results.Ok(result);
    }
}


