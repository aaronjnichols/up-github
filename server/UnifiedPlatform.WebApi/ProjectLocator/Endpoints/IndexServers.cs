using Microsoft.EntityFrameworkCore;
using OpenSearch.Client;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using UnifiedPlatform.ProjectLocator.Models.Models;

namespace UnifiedPlatform.WebApi.ProjectLocator.Endpoints
{
    public static class IndexServerEndpoints
    {
        public static void AddIndexServerEndpoints(this WebApplication app)
        {
            app.MapGet("/projectlocator/indexservers", GetIndexServersAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapGet("/projectlocator/indexservers-expanded", GetIndexServersExpandedAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapGet("/projectlocator/indexservers/{id:int}", GetIndexServerByIdAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapGet("/projectlocator/indexservers/{id:int}/indices", GetIndices).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapDelete("/projectlocator/indexservers/{id:int}/indices/{indexName}", DeleteIndex).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapGet("/projectlocator/indexservers/config/{serverName}", GetIndexServerConfig).RequireAuthorization("ProjectLocatorApiKey");
            app.MapPost("/projectlocator/indexservers", AddIndexServerAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapPut("/projectlocator/indexservers/{id:int}", UpdateIndexServerAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapDelete("/projectlocator/indexservers/{id:int}", RemoveIndexServerAsync).RequireAuthorization("ProjectLocatorAdminOnly");
        }

        public static async Task<IResult> AddIndexServerAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext, IndexServerBindingModel indexServer)
        {
            try
            {
                string serverName = indexServer.Name.Trim().ToUpper();
                var existingIndexServer = await GetIndexServerByName(dbContext, serverName);

                if (existingIndexServer != null)
                    return Results.BadRequest($"Index Server {serverName} already exists.");

                var newIndexServer = new IndexServer
                {
                    Name = indexServer.Name,
                    Description = indexServer.Description,
                    Url = indexServer.Url,
                    CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    ModifiedBy = httpContext.User.Identity?.Name ?? "Unknown",
                    IsEnabled = indexServer.IsEnabled
                };
                dbContext.IndexServers.Add(newIndexServer);
                await dbContext.SaveChangesAsync();
                return Results.Ok((await ToViewModel(dbContext.IndexServers.Where(x => x.Id == newIndexServer.Id))).FirstOrDefault());
            }
            catch
            {
                return Results.Problem("An error occurred while adding the index server.");
            }
        }

        public static async Task<IResult> GetIndexServersExpandedAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            return Results.Ok(await ToExpandedViewModel(dbContext.IndexServers.Where(x => x.IsDeleted == false)));
        }

        public static async Task<IResult> GetIndexServersAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            return Results.Ok(await ToViewModel(dbContext.IndexServers.Where(x => x.IsDeleted == false).OrderByDescending(x => x.Name)));
        }

        public static async Task<IResult> GetIndexServerByIdAsync(int id, HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            var indexServer = (await ToViewModel(dbContext.IndexServers.Where(x => x.Id == id))).FirstOrDefault();

            if (indexServer == null)
                return Results.NotFound();

            return Results.Ok(indexServer);
        }

        public static async Task<IResult> UpdateIndexServerAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext, IndexServerBindingModel indexServer)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            if (!indexServer.Id.HasValue)
                return Results.BadRequest("Invalid index server ID.");

            string serverName = indexServer.Name.Trim().ToUpper();
            var existingIndexServer = await GetIndexServerByName(dbContext, serverName);

            if (existingIndexServer != null && existingIndexServer.Id != indexServer.Id)
                return Results.BadRequest($"Index Server {serverName} already exists.");

            await dbContext.IndexServers
                .Where(x => x.Id == indexServer.Id.Value)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(y => y.Name, serverName)
                    .SetProperty(y => y.Description, indexServer.Description)
                    .SetProperty(y => y.Url, indexServer.Url)
                    .SetProperty(y => y.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                    .SetProperty(y => y.ModifiedBy, currentUsername)
                    .SetProperty(y => y.IsEnabled, indexServer.IsEnabled));

            return Results.Ok((await ToViewModel(dbContext.IndexServers.Where(x => x.Id == indexServer.Id))).FirstOrDefault());
        }

        public static async Task<IResult> RemoveIndexServerAsync(int id, HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            await dbContext.IndexServers
                .Where(x => x.Id == id)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(y => y.IsDeleted, true)
                    .SetProperty(y => y.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeSeconds())
                    .SetProperty(y => y.ModifiedBy, currentUsername));

            return Results.Ok();
        }

        public static async Task<IndexServerExpandedViewModel?> GetIndexServerConfig(string serverName, HttpContext httpContext, ProjectLocatorDataContext dbContext, CancellationToken cancellationToken)
        {
            return (await ToExpandedViewModel(dbContext.IndexServers.Where(x => x.IsDeleted == false && x.Name == serverName))).FirstOrDefault();
        }

        public static async Task<IResult> GetIndices(HttpContext httpContext, int id, ProjectLocatorDataContext dbContext, CancellationToken cancellationToken)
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

        public static async Task<IResult> DeleteIndex(HttpContext httpContext, int id, string indexName, ProjectLocatorDataContext dbContext, CancellationToken cancellationToken)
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

        private static async Task<IndexServerViewModel?> GetIndexServerById(int id, HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            return (await ToViewModel(dbContext.IndexServers.Where(x => x.Id == id))).FirstOrDefault();
        }

        private static async Task<IndexServerViewModel?> GetIndexServerByName(ProjectLocatorDataContext dbContext, string serverName)
        {
            return (await ToViewModel(dbContext.IndexServers.Where(x => x.Name.ToUpper() == serverName))).FirstOrDefault();
        }

        private static async Task<List<IndexServerViewModel>> ToViewModel(IQueryable<IndexServer> indexServers, CancellationToken cancellationToken = default)
        {
            return await indexServers.Select(x => new IndexServerViewModel
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Url = x.Url,
                CreatedUtc = x.CreatedUtc,
                ModifiedUtc = x.ModifiedUtc,
                ModifiedBy = x.ModifiedBy,
                IsEnabled = x.IsEnabled
            }).ToListAsync(cancellationToken);
        }

        private static async Task<List<IndexServerExpandedViewModel>> ToExpandedViewModel(IQueryable<IndexServer> indexServers, CancellationToken cancellationToken = default)
        {
            return await indexServers.Select(x => new IndexServerExpandedViewModel
            {
                Id = x.Id,
                Name = x.Name,
                Description = x.Description,
                Url = x.Url,
                CreatedUtc = x.CreatedUtc,
                ModifiedUtc = x.ModifiedUtc,
                ModifiedBy = x.ModifiedBy,
                IsEnabled = x.IsEnabled,
                ServerFolders = x.ServerFolders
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
