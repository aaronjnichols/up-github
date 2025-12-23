using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.Security;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Endpoints
{
    public static class DocumentSearch
    {
        public static void AddDocumentSearchEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "/search"))
                .WithTags("DocumentSearch");

            group.MapPost("/", SearchDocuments)
                .WithName("SearchDocuments")
                .WithSummary("Search documents and get AI-generated summary")
                .Accepts<DocumentSearchRequest>("application/json")
                .Produces<DocumentSearchResult>(StatusCodes.Status200OK)
                .RequireAuthorization(DocumentProcessorAuthorizationPolicies.DocumentProcessorUserVerification);
        }

        private static async Task<IResult> SearchDocuments(
            [FromBody] DocumentSearchRequest request,
            IDocumentSearchService searchService,
            IDocumentSummaryService documentSummaryService)
        {
            var relevantContext = await searchService.SearchDocuments(request);
            var summary = await documentSummaryService.GetDocumentSummaryAsync(request.Query, relevantContext);
            var relevantChunks = relevantContext.Where(x => summary.ChunksUsed.Any(c => c.ChunkId == x.ChunkId));

            var response = new DocumentSearchResult
            {
                Answer = summary.Answer,
                Chunks = relevantChunks.ToList()
            };

            return Results.Ok(response);
        }
    }
}
