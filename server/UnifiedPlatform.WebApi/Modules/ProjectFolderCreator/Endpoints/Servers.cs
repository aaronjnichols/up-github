using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Security;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator
{
    public static class ServerEndpoints
    {
        public static void AddServerEndpoints(this WebApplication app)
        {
            app.MapGet("/projectfoldercreator/servers", GetAllServersAsync)
                .WithName("GetAllServers")
                .WithSummary("Get all servers")
                .Produces<IEnumerable<ServerViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapGet("/projectfoldercreator/servers/{id}", GetServerByIdAsync)
                .WithName("GetServerById")
                .WithSummary("Get server by ID")
                .Produces<ServerDetailViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapGet("/projectfoldercreator/offices/{officeId}/servers", GetServersByOfficeIdAsync)
                .WithName("GetServersByOfficeId")
                .WithSummary("Get all servers for an office")
                .Produces<IEnumerable<ServerViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapPost("/projectfoldercreator/servers", CreateServerAsync)
                .WithName("CreateServer")
                .WithSummary("Create a new server")
                .Produces<ServerViewModel>(StatusCodes.Status201Created)
                .Accepts<CreateServerRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapPut("/projectfoldercreator/servers/{id}", UpdateServerAsync)
                .WithName("UpdateServer")
                .WithSummary("Update an existing server")
                .Produces<ServerViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<UpdateServerRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapDelete("/projectfoldercreator/servers/{id}", DeleteServerAsync)
                .WithName("DeleteServer")
                .WithSummary("Delete a server")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapPost("/projectfoldercreator/servers/{serverId}/standards", AddStandardToServerAsync)
                .WithName("AddStandardToServer")
                .WithSummary("Add a standard to a server")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<ServerStandardRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapDelete("/projectfoldercreator/servers/{serverId}/standards/{standardId}", RemoveStandardFromServerAsync)
                .WithName("RemoveStandardFromServer")
                .WithSummary("Remove a standard from a server")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);

            app.MapGet("/projectfoldercreator/servers/{id}/directories", GetServerDirectoriesAsync)
                .WithName("GetServerDirectories")
                .WithSummary("Get subdirectories of the server's base directory")
                .Produces<IEnumerable<string>>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapPost("/projectfoldercreator/servers/{id}/directories", CreateServerDirectoryAsync)
                .WithName("CreateServerDirectory")
                .WithSummary("Create a new subdirectory in the server's base directory")
                .Produces(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status400BadRequest)
                .Produces(StatusCodes.Status404NotFound)
                .Accepts<CreateDirectoryRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification);

            app.MapPost("/projectfoldercreator/servers/validate-script", ValidateScriptPathAsync)
                .WithName("ValidateScriptPath")
                .WithSummary("Validate if a script exists at the given path")
                .Produces<bool>(StatusCodes.Status200OK)
                .Accepts<ValidateScriptRequest>("application/json")
                .RequireAuthorization(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification);
        }

        private static async Task<IResult> GetAllServersAsync(IServerService serverService)
        {
            var servers = await serverService.GetAllAsync();
            var viewModels = servers.Select(s => new ServerViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Alias = s.Alias,
                BaseDirectory = s.BaseDirectory,
                OfficeId = s.OfficeId,
                IsParentFolderRequired = s.IsParentFolderRequired,
                ScriptPath = s.ScriptPath,
                Office = new OfficeViewModel
                {
                    Id = s.Office.Id,
                    Name = s.Office.Name
                }
            });
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> GetServerByIdAsync(
            int id,
            IServerService serverService)
        {
            var server = await serverService.GetByIdAsync(id);
            if (server == null)
                return Results.NotFound();

            var viewModel = new ServerDetailViewModel
            {
                Id = server.Id,
                Name = server.Name,
                Alias = server.Alias,
                BaseDirectory = server.BaseDirectory,
                OfficeId = server.OfficeId,
                IsParentFolderRequired = server.IsParentFolderRequired,
                ScriptPath = server.ScriptPath,
                OfficeName = server.Office.Name,
                Standards = server.Standards.Select(st => new StandardViewModel
                {
                    Id = st.Id,
                    Name = st.Name,
                }).ToList()
            };

            return Results.Ok(viewModel);
        }

        private static async Task<IResult> GetServersByOfficeIdAsync(
            int officeId,
            IServerService serverService)
        {
            var servers = await serverService.GetByOfficeIdAsync(officeId);
            var viewModels = servers.Select(s => new ServerViewModel
            {
                Id = s.Id,
                Name = s.Name,
                Alias = s.Alias,
                BaseDirectory = s.BaseDirectory,
                OfficeId = s.OfficeId,
                IsParentFolderRequired = s.IsParentFolderRequired,
                ScriptPath = s.ScriptPath,
                Office = new OfficeViewModel
                {
                    Id = s.Office.Id,
                    Name = s.Office.Name
                }
            });
            return Results.Ok(viewModels);
        }

        private static async Task<IResult> CreateServerAsync(
            CreateServerRequest request,
            IOfficeService officeService,
            IServerService serverService)
        {
            var server = new ProjectFolderCreatorServer
            {
                Name = request.Name,
                Alias = request.Alias,
                BaseDirectory = request.BaseDirectory,
                OfficeId = request.OfficeId,
                IsParentFolderRequired = request.IsParentFolderRequired,
                ScriptPath = request.ScriptPath
            };

            var created = await serverService.CreateAsync(server);
            var office = await officeService.GetByIdAsync(server.OfficeId);

            var viewModel = new ServerViewModel
            {
                Id = created.Id,
                Name = created.Name,
                Alias = created.Alias,
                BaseDirectory = created.BaseDirectory,
                OfficeId = created.OfficeId,
                IsParentFolderRequired = created.IsParentFolderRequired,
                ScriptPath = created.ScriptPath,
                Office = new OfficeViewModel
                {
                    Id = office!.Id,
                    Name = office!.Name
                }
            };

            return Results.Created($"/projectfoldercreator/servers/{created.Id}", viewModel);
        }

        private static async Task<IResult> UpdateServerAsync(
            int id,
            UpdateServerRequest request,
            IServerService serverService)
        {
            var server = new ProjectFolderCreatorServer
            {
                Name = request.Name,
                Alias = request.Alias,
                BaseDirectory = request.BaseDirectory,
                OfficeId = request.OfficeId,
                IsParentFolderRequired = request.IsParentFolderRequired,
                ScriptPath = request.ScriptPath
            };

            var updated = await serverService.UpdateAsync(id, server);
            if (updated == null)
                return Results.NotFound();

            var viewModel = new ServerViewModel
            {
                Id = updated.Id,
                Name = updated.Name,
                Alias = updated.Alias,
                BaseDirectory = updated.BaseDirectory,
                OfficeId = updated.OfficeId,
                IsParentFolderRequired = updated.IsParentFolderRequired,
                ScriptPath = updated.ScriptPath,
                Office = new OfficeViewModel
                {
                    Id = updated.Office.Id,
                    Name = updated.Office.Name
                }
            };

            return Results.Ok(viewModel);
        }

        private static async Task<IResult> DeleteServerAsync(
            int id,
            IServerService serverService)
        {
            var deleted = await serverService.DeleteAsync(id);
            return deleted ? Results.NoContent() : Results.NotFound();
        }

        private static async Task<IResult> AddStandardToServerAsync(
            int serverId,
            ServerStandardRequest request,
            IServerService serverService)
        {
            var success = await serverService.AddStandardToServerAsync(serverId, request.StandardId);
            return success ? Results.Ok() : Results.NotFound();
        }

        private static async Task<IResult> RemoveStandardFromServerAsync(
            int serverId,
            int standardId,
            IServerService serverService)
        {
            var success = await serverService.RemoveStandardFromServerAsync(serverId, standardId);
            return success ? Results.NoContent() : Results.NotFound();
        }

        private static async Task<IResult> GetServerDirectoriesAsync(
            int id,
            IServerService serverService)
        {
            var directories = await serverService.GetDirectoriesAsync(id);
            return Results.Ok(directories);
        }

        private static async Task<IResult> CreateServerDirectoryAsync(
            int id,
            CreateDirectoryRequest request,
            IServerService serverService)
        {
            var success = await serverService.CreateDirectoryAsync(id, request.DirectoryName);
            return success ? Results.Ok() : Results.BadRequest("Failed to create directory or directory already exists.");
        }

        private static async Task<IResult> ValidateScriptPathAsync(
            ValidateScriptRequest request,
            IServerService serverService)
        {
            var isValid = await serverService.ValidateScriptPathAsync(request.ScriptPath);
            return Results.Ok(isValid);
        }
    }
}
