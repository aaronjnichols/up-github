using UnifiedPlatform.Common.Results;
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
                    return Error.Validation("Unable to determine current user").ToProblemResult();

                var visionUser = await visionService.GetVisionUserFromUsername(currentUsername);

                if (visionUser.IsFailure)
                    return Error.Validation("Unable to find Vision user").ToProblemResult();

                var hierarchy = await visionService.GetHierarchyForEmployeeNumber(visionUser.Value.EmployeeNumber);

                if (hierarchy.IsFailure)
                    return Error.Validation("Unable to load hierarchy").ToProblemResult();

                return Results.Ok(hierarchy.Value);
            }).WithName("GetAllVisionEmployees");
        }
    }
}
