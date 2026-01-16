using Microsoft.AspNetCore.Mvc;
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
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapGet("/{id}", GetModuleSecurityGroup)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapPost("/", CreateModuleSecurityGroup)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapPut("/{id}", UpdateModuleSecurityGroup)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapDelete("/{id}", DeleteModuleSecurityGroup)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);

            group.MapGet("/modules", GetAvailableModules)
                .RequireAuthorization(NavigationRouteAuthorizationPolicies.NavigationRouteAdminVerification);
        }

        private static async Task<IResult> GetAllModuleSecurityGroups(
            IModuleSecurityService moduleSecurityService)
        {
            var groups = await moduleSecurityService.GetAllSecurityGroupsAsync();
            return Results.Ok(groups);
        }

        private static async Task<IResult> GetModuleSecurityGroup(
            int id,
            IModuleSecurityService moduleSecurityService)
        {
            var group = await moduleSecurityService.GetSecurityGroupByIdAsync(id);
            return group is null ? Results.NotFound() : Results.Ok(group);
        }

        private static async Task<IResult> CreateModuleSecurityGroup(
            [FromBody] ModuleSecurityGroupSubmission submission,
            IClaimsService claimsService,
            IModuleSecurityService moduleSecurityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            var created = await moduleSecurityService.CreateSecurityGroupAsync(submission, user);
            claimsService.InvalidateAllCache();

            return Results.Created($"/navigation-routes/module-security/{created.Id}", created);
        }

        private static async Task<IResult> UpdateModuleSecurityGroup(
            int id,
            [FromBody] ModuleSecurityGroupSubmission submission,
            IClaimsService claimsService,
            IModuleSecurityService moduleSecurityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            await moduleSecurityService.UpdateSecurityGroupAsync(id, submission, user);
            claimsService.InvalidateAllCache();
            return Results.NoContent();
        }

        private static async Task<IResult> DeleteModuleSecurityGroup(
            int id,
            IClaimsService claimsService,
            IModuleSecurityService moduleSecurityService,
            HttpContext context)
        {
            var user = context.User.Identity?.Name ?? "Unknown";
            await moduleSecurityService.DeleteSecurityGroupAsync(id, user);
            claimsService.InvalidateAllCache();
            return Results.NoContent();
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
