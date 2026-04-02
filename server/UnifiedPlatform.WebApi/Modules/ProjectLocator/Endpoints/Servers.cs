using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectLocatorSchema;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectLocator.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator
{
    public static class ServerEndpoints
    {
        public static void AddServerEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/servers"), GetServersAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/servers/{id:int}"), GetServerByIdAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/servers"), AddServerAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapPut(UrlExtensions.CombineUrlPath(module.RootPath, "/servers/{id:int}"), UpdateServerAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapDelete(UrlExtensions.CombineUrlPath(module.RootPath, "/servers/{id:int}"), RemoveServerAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
        }

        public static async Task<IResult> AddServerAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext, ServerBindingModel server)
        {
            try
            {
                string serverName = server.Name.Trim().ToUpper();
                var existingServer = await GetServerByName(dbContext, serverName);

                if (existingServer != null)
                    return Error.Validation($"{serverName} already exists.").ToProblemResult();

                var newServer = new ProjectLocatorServer
                {
                    Name = server.Name,
                    Description = server.Description
                };
                dbContext.ProjectLocatorServers.Add(newServer);
                await dbContext.SaveChangesAsync();
                return Results.Ok((await ToViewModel(dbContext.ProjectLocatorServers.Where(x => x.Id == newServer.Id))).FirstOrDefault());
            }
            catch
            {
                return Results.InternalServerError("An error occurred while adding the server.");
            }
        }

        public static async Task<IResult> GetServersAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            return Results.Ok(await ToViewModel(dbContext.ProjectLocatorServers.Where(x => x.IsDeleted == false).OrderBy(x => x.Name)));
        }

        public static async Task<IResult> GetServerByIdAsync(int id, HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            return Results.Ok((await ToViewModel(dbContext.ProjectLocatorServers.Where(x => x.Id == id))).FirstOrDefault());
        }

        public static async Task<IResult> UpdateServerAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext, ServerViewModel server)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            server.Name = server.Name.ToUpper();
            server.Description = server.Description.Trim();

            await dbContext.ProjectLocatorServers
                .Where(x => x.Id == server.Id && x.IsDeleted == false)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(s => s.Name, server.Name)
                    .SetProperty(s => s.Description, server.Description)
                    .SetProperty(s => s.ModifiedBy, currentUsername)
                    .SetProperty(s => s.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));

            return Results.Ok(server);
        }

        public static async Task<IResult> RemoveServerAsync(int id, HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            await dbContext.ProjectLocatorServers
                .Where(x => x.Id == id && x.IsDeleted == false)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(s => s.IsDeleted, true)
                    .SetProperty(s => s.ModifiedBy, currentUsername)
                    .SetProperty(s => s.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));

            return Results.Ok();
        }

        private static async Task<ServerViewModel?> GetServerByName(UnifiedPlatformDataContext dbContext, string name)
        {
            return (await ToViewModel(dbContext.ProjectLocatorServers
                    .Where(x => x.Name == name && !x.IsDeleted)))
                    .FirstOrDefault();
        }

        private static async Task<List<ServerViewModel>> ToViewModel(IQueryable<ProjectLocatorServer> servers)
        {
            return await servers
                .Where(x => !x.IsDeleted)
                .Select(x => new ServerViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description,
                    CreatedUtc = x.CreatedUtc,
                    CreatedBy = x.CreatedBy,
                    ModifiedBy = x.ModifiedBy,
                    ModifiedUtc = x.ModifiedUtc,
                    ServerFolders = x.ProjectLocatorServerFolders.Select(sf => new ServerFolderViewModel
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
                        ModifiedBy = sf.ModifiedBy,
                        ModifiedUtc = sf.ModifiedUtc,
                        IndexServer = new IndexServerViewModel
                        {
                            Id = sf.IndexServer.Id,
                            Name = sf.IndexServer.Name,
                            Url = sf.IndexServer.Url,
                            Description = sf.IndexServer.Description,
                            CreatedUtc = sf.IndexServer.CreatedUtc,
                            CreatedBy = sf.IndexServer.CreatedBy,
                            ModifiedBy = sf.IndexServer.ModifiedBy,
                            ModifiedUtc = sf.IndexServer.ModifiedUtc,
                            IsEnabled = sf.IndexServer.IsEnabled
                        }
                    }).ToList()
                }).ToListAsync();
        }
    }
}
