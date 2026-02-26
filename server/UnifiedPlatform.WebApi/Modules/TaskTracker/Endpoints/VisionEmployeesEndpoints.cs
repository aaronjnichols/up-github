using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class VisionEmployeesEndpoints
    {
        public static void AddVisionEmployeesEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(UrlExtensions.CombineUrlPath(module.RootPath, "vision")).WithTags("Vision Employees");

            group.MapGet("/hierarchy", async (ICurrentUserService currentUserService, IVisionService visionService) =>
            {
                var currentUsername = currentUserService.GetCurrentUser();

                if (string.IsNullOrWhiteSpace(currentUsername))
                    return Results.BadRequest("Unable to determine current user");

                var visionUser = await visionService.GetVisionUserFromUsername(currentUsername);

                if (visionUser.IsFailure)
                    return Results.BadRequest("Unable to find Vision user");

                var hierarchy = await visionService.GetHierarchyForEmployeeNumber(visionUser.Value.EmployeeNumber);

                if (hierarchy.IsFailure)
                    return Results.BadRequest("Unable to load hierarchy");

                return Results.Ok(hierarchy.Value);
            }).WithName("GetAllVisionEmployees");
        }
    }
}
