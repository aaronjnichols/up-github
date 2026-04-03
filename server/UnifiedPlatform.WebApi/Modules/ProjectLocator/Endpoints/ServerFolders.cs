using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectLocatorSchema;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.ProjectLocator.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectLocator
{
    public static class ServerFolderEndpoints
    {
        public static void AddServerFolderEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/serverfolders"), GetServerFoldersAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/serverfolders/{id:int}"), GetServerFolderByIdAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "/serverfolders"), AddServerFolderAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
            app.MapPut(UrlExtensions.CombineUrlPath(module.RootPath, "/serverfolders/{id:int}"), UpdateServerFolderAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOrApiKey);
            app.MapDelete(UrlExtensions.CombineUrlPath(module.RootPath, "/serverfolders/{id:int}"), RemoveServerFolderAsync).RequireAuthorization(ProjectLocatorAuthorizationPolicies.ProjectLocatorAdminOnly);
        }

        public static async Task<IResult> AddServerFolderAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext, ServerFolderBindingModel serverFolder)
        {
            try
            {
                string absolutePath = serverFolder.AbsolutePath.Trim();

                var existingIndexName = dbContext.ProjectLocatorServerFolders.Any(x => x.IsDeleted == false && x.IndexServerId == serverFolder.IndexServerId && x.IndexName == serverFolder.IndexName);

                if (existingIndexName)
                    return Error.Validation($"{serverFolder.IndexName} already in use.").ToProblemResult();

                var existingServerFolder = (await ToViewModel(dbContext.ProjectLocatorServerFolders
                    .Where(x => x.IsDeleted == false && x.ServerId == serverFolder.ServerId && x.AbsolutePath == absolutePath))).FirstOrDefault();

                if (existingServerFolder != null)
                    return Results.Ok(existingServerFolder);

                var newServerFolder = new ProjectLocatorServerFolder
                {
                    ServerId = serverFolder.ServerId,
                    IndexServerId = serverFolder.IndexServerId,
                    AbsolutePath = serverFolder.AbsolutePath,
                    PathAlias = serverFolder.PathAlias,
                    IndexName = serverFolder.IndexName,
                    MinutesBetweenScans = serverFolder.MinutesBetweenScans,
                    IsEnabled = serverFolder.IsEnabled,
                };
                dbContext.ProjectLocatorServerFolders.Add(newServerFolder);
                await dbContext.SaveChangesAsync();
                return Results.Ok((await ToViewModel(dbContext.ProjectLocatorServerFolders.Where(x => x.Id == newServerFolder.Id))).FirstOrDefault());
            }
            catch (Exception ex)
            {
                // TODO: Log
                return Results.InternalServerError(ex.Message);
            }
        }

        public static async Task<IResult> GetServerFoldersAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            return Results.Ok(await ToViewModel(dbContext.ProjectLocatorServerFolders.Where(x => x.IsDeleted == false)));
        }

        public static async Task<IResult> GetServerFolderByIdAsync(int id, HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            return Results.Ok((await ToViewModel(dbContext.ProjectLocatorServerFolders.Where(x => x.Id == id))).FirstOrDefault());
        }

        public static async Task<IResult> UpdateServerFolderAsync(HttpContext httpContext, UnifiedPlatformDataContext dbContext, ServerFolderViewModel serverFolder)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            await dbContext.ProjectLocatorServerFolders
                .Where(x => x.Id == serverFolder.Id)
                .ExecuteUpdateAsync(sf => sf
                    .SetProperty(s => s.ServerId, serverFolder.ServerId)
                    .SetProperty(s => s.IndexServerId, serverFolder.IndexServerId)
                    .SetProperty(s => s.AbsolutePath, serverFolder.AbsolutePath)
                    .SetProperty(s => s.PathAlias, serverFolder.PathAlias)
                    .SetProperty(s => s.IndexName, serverFolder.IndexName)
                    .SetProperty(s => s.MinutesBetweenScans, serverFolder.MinutesBetweenScans)
                    .SetProperty(s => s.LastScanStartedUtc, serverFolder.LastScanStartedUtc)
                    .SetProperty(s => s.LastScanFinishedUtc, serverFolder.LastScanFinishedUtc)
                    .SetProperty(s => s.IsEnabled, serverFolder.IsEnabled)
                    .SetProperty(s => s.ModifiedBy, currentUsername)
                    .SetProperty(s => s.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));
            return Results.Ok((await ToViewModel(dbContext.ProjectLocatorServerFolders.Where(x => x.Id == serverFolder.Id))).FirstOrDefault());
        }

        public static async Task<IResult> RemoveServerFolderAsync(int id, HttpContext httpContext, UnifiedPlatformDataContext dbContext)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            await dbContext.ProjectLocatorServerFolders
                .Where(x => x.Id == id)
                .ExecuteUpdateAsync(sf => sf
                    .SetProperty(s => s.IsDeleted, true)
                    .SetProperty(s => s.ModifiedBy, currentUsername)
                    .SetProperty(s => s.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));

            return Results.Ok();
        }

        private static async Task<List<ServerFolderExpandedViewModel>> ToViewModel(IQueryable<ProjectLocatorServerFolder> serverFolders)
        {
            return await serverFolders.Select(sf => new ServerFolderExpandedViewModel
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
                IndexServer = new IndexServerViewModel
                {
                    Id = sf.IndexServer.Id,
                    Name = sf.IndexServer.Name,
                    Description = sf.IndexServer.Description,
                    Url = sf.IndexServer.Url,
                    CreatedUtc = sf.IndexServer.CreatedUtc,
                    CreatedBy = sf.IndexServer.CreatedBy,
                    ModifiedBy = sf.IndexServer.ModifiedBy,
                    ModifiedUtc = sf.IndexServer.ModifiedUtc,
                    IsEnabled = sf.IndexServer.IsEnabled
                },
                Server = new ServerViewModel
                {
                    Id = sf.Server.Id,
                    Name = sf.Server.Name,
                    Description = sf.Server.Description,
                    CreatedUtc = sf.Server.CreatedUtc,
                    CreatedBy = sf.Server.CreatedBy,
                    ModifiedBy = sf.Server.ModifiedBy,
                    ModifiedUtc = sf.Server.ModifiedUtc,
                }
            }).ToListAsync();
        }
    }
}
