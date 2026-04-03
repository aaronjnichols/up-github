using Microsoft.EntityFrameworkCore;
using OpenSearch.Client;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectLocatorSchema;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectLocator.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator
{
    public static class IndexServerEndpoints
    {
        public static void AddIndexServerEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers"), GetIndexServersAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers-expanded"), GetIndexServersExpandedAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers/{id:int}"), GetIndexServerByIdAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers/{id:int}/indices"), GetIndices).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapDelete(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers/{id:int}/indices/{indexName}"), DeleteIndex).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers/config/{serverName}"), GetIndexServerConfig).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorApiKey);
            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers"), AddIndexServerAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapPut(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers/{id:int}"), UpdateIndexServerAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapDelete(UrlExtensions.CombineUrlPath(module.RootPath, "/indexservers/{id:int}"), RemoveIndexServerAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
        }

        public static async Task<IResult> AddIndexServerAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext, IndexServerBindingModel indexServer)
        {
            try
            {
                string serverName = indexServer.Name.Trim().ToUpper();
                var existingIndexServer = await GetIndexServerByName(dbContext, serverName);

                if (existingIndexServer != null)
                    return Error.Validation($"Index Server {serverName} already exists.").ToProblemResult();

                var newIndexServer = new ProjectLocatorIndexServer
                {
                    Name = indexServer.Name,
                    Description = indexServer.Description,
                    Url = indexServer.Url,
                    IsEnabled = indexServer.IsEnabled
                };
                dbContext.ProjectLocatorIndexServers.Add(newIndexServer);
                await dbContext.SaveChangesAsync();
                return Results.Ok((await ToViewModel(dbContext.ProjectLocatorIndexServers.Where(x => x.Id == newIndexServer.Id))).FirstOrDefault());
            }
            catch
            {
                return Error.Internal("An error occurred while adding the index server.").ToProblemResult();
            }
        }

        public static async Task<IResult> GetIndexServersExpandedAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            return Results.Ok(await ToExpandedViewModel(dbContext.ProjectLocatorIndexServers.Where(x => x.IsDeleted == false)));
        }

        public static async Task<IResult> GetIndexServersAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            return Results.Ok(await ToViewModel(dbContext.ProjectLocatorIndexServers.Where(x => x.IsDeleted == false).OrderByDescending(x => x.Name)));
        }

        public static async Task<IResult> GetIndexServerByIdAsync(int id, HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            var indexServer = (await ToViewModel(dbContext.ProjectLocatorIndexServers.Where(x => x.Id == id))).FirstOrDefault();

            if (indexServer == null)
                return Results.NotFound();

            return Results.Ok(indexServer);
        }

        public static async Task<IResult> UpdateIndexServerAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext, IndexServerBindingModel indexServer)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            if (!indexServer.Id.HasValue)
                return Error.Validation("Invalid index server ID.").ToProblemResult();

            string serverName = indexServer.Name.Trim().ToUpper();
            var existingIndexServer = await GetIndexServerByName(dbContext, serverName);

            if (existingIndexServer != null && existingIndexServer.Id != indexServer.Id)
                return Error.Validation($"Index Server {serverName} already exists.").ToProblemResult();

            await dbContext.ProjectLocatorIndexServers
                .Where(x => x.Id == indexServer.Id.Value)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(y => y.Name, serverName)
                    .SetProperty(y => y.Description, indexServer.Description)
                    .SetProperty(y => y.Url, indexServer.Url)
                    .SetProperty(y => y.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                    .SetProperty(y => y.ModifiedBy, currentUsername)
                    .SetProperty(y => y.IsEnabled, indexServer.IsEnabled));

            return Results.Ok((await ToViewModel(dbContext.ProjectLocatorIndexServers.Where(x => x.Id == indexServer.Id))).FirstOrDefault());
        }

        public static async Task<IResult> RemoveIndexServerAsync(int id, HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            await dbContext.ProjectLocatorIndexServers
                .Where(x => x.Id == id)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(y => y.IsDeleted, true)
                    .SetProperty(y => y.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds())
                    .SetProperty(y => y.ModifiedBy, currentUsername));

            return Results.Ok();
        }

        public static async Task<IndexServerExpandedViewModel?> GetIndexServerConfig(string serverName, HttpContext httpContext, UnifiedPlatformDataContext dbContext, CancellationToken cancellationToken)
        {
            return (await ToExpandedViewModel(dbContext.ProjectLocatorIndexServers.Where(x => x.IsDeleted == false && x.Name == serverName))).FirstOrDefault();
        }

        public static async Task<IResult> GetIndices(HttpContext httpContext, int id, UnifiedPlatformDataContext dbContext, CancellationToken cancellationToken)
        {
            var indexServer = await GetIndexServerById(id, httpContext, dbContext);

            if (indexServer == null || string.IsNullOrWhiteSpace(indexServer.Url))
            {
                return Results.NotFound();
            }

            var client = new OpenSearchClient(new Uri(indexServer.Url));
            var indicesResult = await client.Cat.IndicesAsync(ct: cancellationToken);

            if (indicesResult.IsValid)
            {
                return Results.Ok(indicesResult.Records
                    .Where(x => x.Replica == "1")
                    .Select(x => new IndexServerIndexViewModel
                    {
                        Name = x.Index,
                        Status = x.Status,
                        Size = x.StoreSize,
                        DocumentCount = string.IsNullOrWhiteSpace(x.DocsCount) ? 0 : Convert.ToInt32(x.DocsCount)
                    })
                    .OrderBy(x => x.Name));
            }

            return Results.Ok(Enumerable.Empty<IndexServerIndexViewModel>());
        }

        public static async Task<IResult> DeleteIndex(HttpContext httpContext, int id, string indexName, UnifiedPlatformDataContext dbContext, CancellationToken cancellationToken)
        {
            var indexServer = await GetIndexServerById(id, httpContext, dbContext);

            if (indexServer == null || string.IsNullOrWhiteSpace(indexServer.Url))
            {
                return Results.NotFound();
            }

            var client = new OpenSearchClient(new Uri(indexServer.Url));
            var deleteResult = await client.Indices.DeleteAsync(new DeleteIndexRequest(Indices.Index(indexName)));

            if (deleteResult.IsValid)
            {
                return Results.Ok();
            }
            else
            {
                return Results.InternalServerError();
            }
        }

        private static async Task<IndexServerViewModel?> GetIndexServerById(int id, HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            return (await ToViewModel(dbContext.ProjectLocatorIndexServers.Where(x => x.Id == id))).FirstOrDefault();
        }

        private static async Task<IndexServerViewModel?> GetIndexServerByName(UnifiedPlatformDataContext dbContext, string serverName)
        {
            return (await ToViewModel(dbContext.ProjectLocatorIndexServers.Where(x => x.Name.ToUpper() == serverName))).FirstOrDefault();
        }

        private static async Task<List<IndexServerViewModel>> ToViewModel(IQueryable<ProjectLocatorIndexServer> indexServers, CancellationToken cancellationToken = default)
        {
            return await indexServers.Select(x => new IndexServerViewModel
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Url = x.Url,
                CreatedUtc = x.CreatedUtc,
                CreatedBy = x.CreatedBy,
                ModifiedUtc = x.ModifiedUtc,
                ModifiedBy = x.ModifiedBy,
                IsEnabled = x.IsEnabled
            }).ToListAsync(cancellationToken);
        }

        private static async Task<List<IndexServerExpandedViewModel>> ToExpandedViewModel(IQueryable<ProjectLocatorIndexServer> indexServers, CancellationToken cancellationToken = default)
        {
            return await indexServers.Select(x => new IndexServerExpandedViewModel
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Url = x.Url,
                CreatedUtc = x.CreatedUtc,
                CreatedBy = x.CreatedBy,
                ModifiedUtc = x.ModifiedUtc,
                ModifiedBy = x.ModifiedBy,
                IsEnabled = x.IsEnabled,
                ServerFolders = x.ProjectLocatorServerFolders
                    .Where(sf => sf.IsDeleted == false)
                    .Select(sf => new ServerFolderExpandedViewModel
                    {
                        Id = sf.Id,
                        ServerId = sf.ServerId,
                        IndexServerId = sf.IndexServerId,
                        AbsolutePath = sf.AbsolutePath,
                        PathAlias = sf.PathAlias ?? string.Empty,
                        IndexName = sf.IndexName ?? string.Empty,
                        MinutesBetweenScans = sf.MinutesBetweenScans,
                        LastScanStartedUtc = sf.LastScanStartedUtc,
                        LastScanFinishedUtc = sf.LastScanFinishedUtc,
                        IsEnabled = sf.IsEnabled,
                        CreatedUtc = sf.CreatedUtc,
                        ModifiedUtc = sf.ModifiedUtc,
                        ModifiedBy = sf.ModifiedBy,
                        Server = new ServerViewModel
                        {
                            Id = sf.Server.Id,
                            Name = sf.Server.Name,
                            Description = sf.Server.Description,
                            CreatedUtc = sf.Server.CreatedUtc,
                            CreatedBy = sf.Server.CreatedBy,
                            ModifiedBy = sf.Server.ModifiedBy,
                            ModifiedUtc = sf.Server.ModifiedUtc
                        }
                    })
                    .OrderBy(x => x.PathAlias)
                    .ToList()
            }).ToListAsync(cancellationToken);
        }
    }
}
