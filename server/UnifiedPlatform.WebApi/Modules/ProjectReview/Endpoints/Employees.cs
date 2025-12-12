using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules;
using UnifiedPlatform.WebApi.ProjectReview.Security;

namespace UnifiedPlatform.WebApi.ProjectReview.Endpoints
{
    public static class Employees
    {
        public static void AddEmployeeEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "/employees/project-managers"), GetProjectManagers);
        }

        public static async Task<IResult> GetProjectManagers(IUserContext userContext)
        {
            return Results.Ok(await userContext.GetProjectManagers());
        }
    }
}
