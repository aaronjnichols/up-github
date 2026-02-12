using Microsoft.AspNetCore.Mvc;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.NavigationRoutes.Security;

namespace UnifiedPlatform.WebApi.Modules.NavigationRoutes.Endpoints
{
    public static class ModuleSecurityEndpoints
    {
        public static void AddModuleSecurityEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "/module-security"))
                .WithTags("Module Security");

            group.MapGet("/", GetAllModuleSecurityGroups)
                .Produces<List<ModuleSecurityGroupDto>>(StatusCodes.Status200OK)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapGet("/{id}", GetModuleSecurityGroup)
                .Produces<ModuleSecurityGroupDto>(StatusCodes.Status200OK)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapPost("/", CreateModuleSecurityGroup)
                .Produces<ModuleSecurityGroupDto>(StatusCodes.Status201Created)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapPut("/{id}", UpdateModuleSecurityGroup)
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapDelete("/{id}", DeleteModuleSecurityGroup)
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapGet("/modules", GetAvailableModules)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);
        }

        private static async Task<IResult> GetAllModuleSecurityGroups(
            IModuleSecurityService moduleSecurityService)
        {
            var result = await moduleSecurityService.GetAllSecurityGroupsAsync();

            return result.Match(
                onSuccess: groups => Results.Ok(groups),
                onFailure: error => Results.Problem(error.Description));
        }

        private static async Task<IResult> GetModuleSecurityGroup(
            int id,
            IModuleSecurityService moduleSecurityService)
        {
            var result = await moduleSecurityService.GetSecurityGroupByIdAsync(id);

            return result.Match(
                onSuccess: group => Results.Ok(group),
                onFailure: error => error.Code == "NotFound"
                    ? Results.NotFound(error.Description)
                    : Results.Problem(error.Description));
        }

        private static async Task<IResult> CreateModuleSecurityGroup(
            [FromBody] ModuleSecurityGroupSubmission submission,
            IClaimsService claimsService,
            IModuleSecurityService moduleSecurityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            var result = await moduleSecurityService.CreateSecurityGroupAsync(submission, user);

            return result.Match(
                onSuccess: created =>
                {
                    claimsService.InvalidateAllCache();
                    return Results.Created($"/navigation-routes/module-security/{created.Id}", created);
                },
                onFailure: error => Results.Problem(error.Description));
        }

        private static async Task<IResult> UpdateModuleSecurityGroup(
            int id,
            [FromBody] ModuleSecurityGroupSubmission submission,
            IClaimsService claimsService,
            IModuleSecurityService moduleSecurityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            var result = await moduleSecurityService.UpdateSecurityGroupAsync(id, submission, user);

            return result.Match(
                onSuccess: () =>
                {
                    claimsService.InvalidateAllCache();
                    return Results.NoContent();
                },
                onFailure: error => error.Code == "NotFound"
                    ? Results.NotFound(error.Description)
                    : Results.Problem(error.Description));
        }

        private static async Task<IResult> DeleteModuleSecurityGroup(
            int id,
            IClaimsService claimsService,
            IModuleSecurityService moduleSecurityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            var result = await moduleSecurityService.DeleteSecurityGroupAsync(id, user);

            return result.Match(
                onSuccess: () =>
                {
                    claimsService.InvalidateAllCache();
                    return Results.NoContent();
                },
                onFailure: error => error.Code == "NotFound"
                    ? Results.NotFound(error.Description)
                    : Results.Problem(error.Description));
        }

        private static IResult GetAvailableModules(IModuleRegistry moduleRegistry)
        {
            var modules = moduleRegistry.GetAllModules()
                .Where(m => m.RoleTypes.Length > 0)
                .OrderBy(m => m.DisplayName)
                .Select(m => new
                {
                    m.ModuleCode,
                    Name = m.DisplayName,
                    RoleTypes = m.RoleTypes.Select(r => r.Name).ToArray()
                });

            return Results.Ok(modules);
        }
    }
}
