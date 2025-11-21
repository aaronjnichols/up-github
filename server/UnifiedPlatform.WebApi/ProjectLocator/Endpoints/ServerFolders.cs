using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using UnifiedPlatform.ProjectLocator.Models.Models;

namespace UnifiedPlatform.WebApi.ProjectLocator.Endpoints
{
    public static class ServerFolderEndpoints
    {
        public static void AddServerFolderEndpoints(this WebApplication app)
        {
            app.MapGet("/projectlocator/serverfolders", GetServerFoldersAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapGet("/projectlocator/serverfolders/{id:int}", GetServerFolderByIdAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapPost("/projectlocator/serverfolders", AddServerFolderAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapPut("/projectlocator/serverfolders/{id:int}", UpdateServerFolderAsync).RequireAuthorization("ProjectLocatorAdminOrApiKey");
            app.MapDelete("/projectlocator/serverfolders/{id:int}", RemoveServerFolderAsync).RequireAuthorization("ProjectLocatorAdminOnly");
        }

        public static async Task<IResult> AddServerFolderAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext, ServerFolderBindingModel serverFolder)
        {
            try
            {
                string absolutePath = serverFolder.AbsolutePath.Trim();

                var existingIndexName = dbContext.ServerFolders.Any(x => x.IsDeleted == false && x.IndexServerId == serverFolder.IndexServerId && x.IndexName == serverFolder.IndexName);

                if (existingIndexName)
                    return Results.BadRequest($"{serverFolder.IndexName} already in use.");

                var existingServerFolder = (await ToViewModel(dbContext.ServerFolders
                    .Where(x => x.IsDeleted == false && x.ServerId == serverFolder.ServerId && x.AbsolutePath == absolutePath))).FirstOrDefault();

                if (existingServerFolder != null)
                    return Results.Ok(existingServerFolder);

                var newServerFolder = new ServerFolder
                {
                    ServerId = serverFolder.ServerId,
                    IndexServerId = serverFolder.IndexServerId,
                    AbsolutePath = serverFolder.AbsolutePath,
                    PathAlias = serverFolder.PathAlias,
                    IndexName = serverFolder.IndexName,
                    MinutesBetweenScans = serverFolder.MinutesBetweenScans,
                    IsEnabled = serverFolder.IsEnabled,
                    CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    ModifiedBy = httpContext.User.Identity?.Name ?? "Unknown"
                };
                dbContext.ServerFolders.Add(newServerFolder);
                await dbContext.SaveChangesAsync();
                return Results.Ok((await ToViewModel(dbContext.ServerFolders.Where(x => x.Id == newServerFolder.Id))).FirstOrDefault());
            }
            catch (Exception ex)
            {
                // TODO: Log
                return Results.InternalServerError(ex.Message);
            }
        }

        public static async Task<IResult> GetServerFoldersAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            return Results.Ok(await ToViewModel(dbContext.ServerFolders.Where(x => x.IsDeleted == false)));
        }

        public static async Task<IResult> GetServerFolderByIdAsync(int id, HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            return Results.Ok((await ToViewModel(dbContext.ServerFolders.Where(x => x.Id == id))).FirstOrDefault());
        }

        public static async Task<IResult> UpdateServerFolderAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext, ServerFolderViewModel serverFolder)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            await dbContext.ServerFolders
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
                    .SetProperty(s => s.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            return Results.Ok((await ToViewModel(dbContext.ServerFolders.Where(x => x.Id == serverFolder.Id))).FirstOrDefault());
        }

        public static async Task<IResult> RemoveServerFolderAsync(int id, HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            await dbContext.ServerFolders
                .Where(x => x.Id == id)
                .ExecuteUpdateAsync(sf => sf
                    .SetProperty(s => s.IsDeleted, true)
                    .SetProperty(s => s.ModifiedBy, currentUsername)
                    .SetProperty(s => s.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

            return Results.Ok();
        }

        private static async Task<List<ServerFolderExpandedViewModel>> ToViewModel(IQueryable<ServerFolder> serverFolders)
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
                    ModifiedBy = sf.Server.ModifiedBy,
                    ModifiedUtc = sf.Server.ModifiedUtc,
                }
            }).ToListAsync();
        }
    }
}
