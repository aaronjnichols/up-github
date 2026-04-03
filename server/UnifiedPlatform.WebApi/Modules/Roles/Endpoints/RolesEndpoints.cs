using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.CurrentUser.ViewModels;
using UnifiedPlatform.WebApi.Modules.Roles.Security;
using UnifiedPlatform.WebApi.Modules.Roles.Services;
using UnifiedPlatform.WebApi.Modules.Roles.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Roles
{
    public static class RolesEndpoints
    {
        public static void AddRolesEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath)
                .WithTags("Roles");

            group.MapGet("/", GetRoles)
                .WithName("GetRoles")
                .WithSummary("Get all roles")
                .Produces<List<RoleViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(RoleAuthorizationPolicies.RoleUserVerification);

            group.MapGet("/navigation-routes", GetNavigationRoutes)
                .WithName("GetNavigationRoutesForRoles")
                .WithSummary("Get all navigation routes")
                .Produces<List<NavigationRouteViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(RoleAuthorizationPolicies.RoleUserVerification);

            group.MapGet("/{id}", GetRole)
                .WithName("GetRole")
                .WithSummary("Get a role by ID")
                .Produces<RoleViewModel>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(RoleAuthorizationPolicies.RoleUserVerification);

            group.MapPost("/", CreateRole)
                .WithName("CreateRole")
                .WithSummary("Create a new role")
                .Accepts<RoleSubmission>("application/json")
                .Produces<RoleViewModel>(StatusCodes.Status201Created)
                .Produces(StatusCodes.Status500InternalServerError)
                .RequireAuthorization(RoleAuthorizationPolicies.RoleAdminVerification);

            group.MapPut("/{id}", UpdateRole)
                .WithName("UpdateRole")
                .WithSummary("Update an existing role")
                .Accepts<RoleSubmission>("application/json")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status500InternalServerError)
                .RequireAuthorization(RoleAuthorizationPolicies.RoleAdminVerification);

            group.MapDelete("/{id}", DeleteRole)
                .WithName("DeleteRole")
                .WithSummary("Delete a role")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .Produces(StatusCodes.Status500InternalServerError)
                .RequireAuthorization(RoleAuthorizationPolicies.RoleAdminVerification);
        }

        private static async Task<IResult> GetRoles(IRolesService rolesService)
        {
            var roles = await rolesService.GetRolesAsync();
            return Results.Ok(roles);
        }

        private static async Task<IResult> GetNavigationRoutes(IRolesService rolesService)
        {
            var routes = await rolesService.GetNavigationRoutesAsync();
            return Results.Ok(routes);
        }

        private static async Task<IResult> GetRole(int id, IRolesService rolesService)
        {
            var role = await rolesService.GetRoleAsync(id);
            return role != null ? Results.Ok(role) : Results.NotFound();
        }

        private static async Task<IResult> CreateRole(
            [FromBody] RoleSubmission roleSubmission,
            IRolesService rolesService,
            HttpContext context)
        {
            try
            {
                var user = context.User.Identity?.Name ?? "Unknown";
                var createdRole = await rolesService.CreateRoleAsync(roleSubmission, user);
                return Results.Created($"/roles/{createdRole.Id}", createdRole);
            }
            catch (Exception ex)
            {
                return Error.Internal(ex.Message).ToProblemResult();
            }
        }

        private static async Task<IResult> UpdateRole(
            int id,
            [FromBody] RoleSubmission roleSubmission,
            IRolesService rolesService,
            HttpContext context)
        {
            try
            {
                var user = context.User.Identity?.Name ?? "Unknown";
                await rolesService.UpdateRoleAsync(id, roleSubmission, user);
                return Results.NoContent();
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (Exception ex)
            {
                return Error.Internal(ex.Message).ToProblemResult();
            }
        }

        private static async Task<IResult> DeleteRole(
            int id,
            IRolesService rolesService,
            HttpContext context)
        {
            try
            {
                var user = context.User.Identity?.Name ?? "Unknown";
                await rolesService.DeleteRoleAsync(id, user);
                return Results.NoContent();
            }
            catch (KeyNotFoundException)
            {
                return Results.NotFound();
            }
            catch (Exception ex)
            {
                return Error.Internal(ex.Message).ToProblemResult();
            }
        }
    }
}
