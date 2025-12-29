using Microsoft.EntityFrameworkCore;
using OpenSearch.Client;
using UnifiedPlatform.Models;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectLocator.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator
{
    public class IndexedFileOrFolder
    {
        public required string Id { get; set; }
        public required string Name { get; set; }
        public required string Path { get; set; }
        public string? Extension { get; set; }
    }

    public static class Search
    {
        public static void AddSearchEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/search/{searchString}"), SearchIndices).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorUser);
        }

        private static async Task<IResult> SearchIndices(string searchString, UnifiedPlatformDataContext dbContext, CancellationToken cancellationToken)
        {
            try
            {
                var uris = await dbContext.ProjectLocatorIndexServers
                    .Where(x => x.IsDeleted == false)
                    .Select(x => new Uri(x.Url))
                    .ToListAsync(cancellationToken);

                var tasks = uris.Select(async uri =>
                {
                    var settings = new ConnectionSettings(uri)
                        .RequestTimeout(TimeSpan.FromSeconds(10));
                    var client = new OpenSearchClient(settings);
                    var indices = client.Cat.Indices();
                    var fileIndices = indices.Records.Where(x => x.Index.EndsWith("-files")).Select(x => x.Index);
                    var folderIndices = indices.Records.Where(x => x.Index.EndsWith("-folders")).Select(x => x.Index);
                    var filesResponse = await client.SearchAsync<IndexedFileOrFolder>(s =>
                        s.Index(string.Join(',', fileIndices)).Size(500)
                        .Query(q => q
                            .Match(m => m
                                .Field(fld => fld.Name)
                                .Query(searchString))), cancellationToken);

                    var foldersResponse = await client.SearchAsync<IndexedFileOrFolder>(s =>
                        s.Index(string.Join(',', folderIndices)).Size(500)
                        .Query(q => q
                            .Match(m => m
                                .Field(fld => fld.Name)
                                .Query(searchString))), cancellationToken);

                    return new
                    {
                        FilesResponse = filesResponse,
                        FoldersResponse = foldersResponse
                    };
                });

                var results = await Task.WhenAll(tasks);

                var fileResults = results
                    .SelectMany(x => x.FilesResponse.Hits
                        .Select(hit => new { Document = hit.Source, Score = hit.Score ?? 0 }))
                    .OrderByDescending(x => x.Score)
                    .Take(2000)
                    .Select(x => new IndexedSearchResult
                    {
                        Id = x.Document.Id,
                        Path = x.Document.Path,
                        Extension = x.Document.Extension
                    });

                var folderResults = results
                    .SelectMany(x => x.FoldersResponse.Hits
                        .Select(hit => new { Document = hit.Source, Score = hit.Score ?? 0 }))
                    .OrderByDescending(x => x.Score)
                    .Take(2000)
                    .Select(x => new IndexedSearchResult
                    {
                        Id = x.Document.Id,
                        Path = x.Document.Path,
                        Extension = x.Document.Extension
                    });

                return Results.Ok(fileResults.Concat(folderResults).ToList());
            }
            catch (Exception ex)
            {
                // TODO: log
                return Results.InternalServerError(ex.Message);
            }
        }
    }
}
