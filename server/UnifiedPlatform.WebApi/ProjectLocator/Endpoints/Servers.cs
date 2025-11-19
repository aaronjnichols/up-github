using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using UnifiedPlatform.ProjectLocator.Models.Models;

namespace UnifiedPlatform.WebApi.ProjectLocator.Endpoints
{
    public static class ServerEndpoints
    {
        public static void AddServerEndpoints(this WebApplication app)
        {
            app.MapGet("/projectlocator/servers", GetServersAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapGet("/projectlocator/servers/{id:int}", GetServerByIdAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapPost("/projectlocator/servers", AddServerAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapPut("/projectlocator/servers/{id:int}", UpdateServerAsync).RequireAuthorization("ProjectLocatorAdminOnly");
            app.MapDelete("/projectlocator/servers/{id:int}", RemoveServerAsync).RequireAuthorization("ProjectLocatorAdminOnly");
        }

        public static async Task<IResult> AddServerAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext, ServerBindingModel server)
        {
            try
            {
                string serverName = server.Name.Trim().ToUpper();
                var existingServer = await GetServerByName(dbContext, serverName);

                if (existingServer != null)
                    return Results.BadRequest($"{serverName} already exists.");

                var newServer = new Server
                {
                    Name = server.Name,
                    Description = server.Description,
                    CreatedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    ModifiedUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    ModifiedBy = httpContext.User.Identity?.Name ?? "Unknown"
                };
                dbContext.Servers.Add(newServer);
                await dbContext.SaveChangesAsync();
                return Results.Ok((await ToViewModel(dbContext.Servers.Where(x => x.Id == newServer.Id))).FirstOrDefault());
            }
            catch
            {
                return Results.InternalServerError("An error occurred while adding the server.");
            }
        }

        public static async Task<IResult> GetServersAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            return Results.Ok(await ToViewModel(dbContext.Servers.Where(x => x.IsDeleted == false).OrderBy(x => x.Name)));
        }

        public static async Task<IResult> GetServerByIdAsync(int id, HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            return Results.Ok((await ToViewModel(dbContext.Servers.Where(x => x.Id == id))).FirstOrDefault());
        }

        public static async Task<IResult> UpdateServerAsync(HttpContext httpContext, ProjectLocatorDataContext dbContext, ServerViewModel server)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            server.Name = server.Name.ToUpper();
            server.Description = server.Description.Trim();

            await dbContext.Servers
                .Where(x => x.Id == server.Id && x.IsDeleted == false)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(s => s.Name, server.Name)
                    .SetProperty(s => s.Description, server.Description)
                    .SetProperty(s => s.ModifiedBy, currentUsername)
                    .SetProperty(s => s.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

            return Results.Ok(server);
        }

        public static async Task<IResult> RemoveServerAsync(int id, HttpContext httpContext, ProjectLocatorDataContext dbContext)
        {
            var currentUsername = httpContext.User.Identity?.Name ?? "Unknown";

            await dbContext.Servers
                .Where(x => x.Id == id && x.IsDeleted == false)
                .ExecuteUpdateAsync(x => x
                    .SetProperty(s => s.IsDeleted, true)
                    .SetProperty(s => s.ModifiedBy, currentUsername)
                    .SetProperty(s => s.ModifiedUtc, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));

            return Results.Ok();
        }

        private static async Task<ServerViewModel?> GetServerByName(ProjectLocatorDataContext dbContext, string name)
        {
            return (await ToViewModel(dbContext.Servers
                    .Where(x => x.Name == name && !x.IsDeleted)))
                    .FirstOrDefault();
        }

        private static async Task<List<ServerViewModel>> ToViewModel(IQueryable<Server> servers)
        {
            return await servers
                .Where(x => !x.IsDeleted)
                .Select(x => new ServerViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    Description = x.Description,
                    CreatedUtc = x.CreatedUtc,
                    ModifiedBy = x.ModifiedBy,
                    ModifiedUtc = x.ModifiedUtc,
                    ServerFolders = x.ServerFolders.Select(sf => new ServerFolderViewModel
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
                            ModifiedBy = sf.IndexServer.ModifiedBy,
                            ModifiedUtc = sf.IndexServer.ModifiedUtc,
                            IsEnabled = sf.IndexServer.IsEnabled
                        }
                    }).ToList()
                }).ToListAsync();
        }
    }
}
