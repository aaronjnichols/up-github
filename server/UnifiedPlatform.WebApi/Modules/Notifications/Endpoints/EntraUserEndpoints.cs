using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.ExtensionMethods;
using UnifiedPlatform.WebApi.Modules.Notifications.Security;
using UnifiedPlatform.WebApi.Modules.Notifications.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Notifications.Endpoints
{
    public static class EntraUserEndpoints
    {
        public static void AddEntraUserEndpoints(this WebApplication app, IModule module)
        {
            app.MapGet(UrlExtensions.CombineUrlPath(module.RootPath, "entra-users"), GetAllEntraUsers)
                .WithName("GetAllEntraUsers")
                .WithSummary("Get all Entra users")
                .Produces<List<EntraUserViewModel>>(StatusCodes.Status200OK)
                .RequireAuthorization(NotificationAuthorizationPolicies.NotificationAdminVerification);

            app.MapPost(UrlExtensions.CombineUrlPath(module.RootPath, "entra-users/{id:int}/refresh"), RefreshEntraUser)
                .WithName("RefreshEntraUser")
                .WithSummary("Refresh a single Entra user's details from Microsoft Graph")
                .Produces(StatusCodes.Status204NoContent)
                .Produces(StatusCodes.Status404NotFound)
                .RequireAuthorization(NotificationAuthorizationPolicies.NotificationAdminVerification);
        }

        private static async Task<IResult> GetAllEntraUsers(IEntraUserService entraUserService)
        {
            var users = await entraUserService.GetAllUsersAsync();
            return Results.Ok(users.Select(u => new EntraUserViewModel
            {
                Id = u.Id,
                EntraId = u.EntraId,
                Email = u.Email,
                DisplayName = u.DisplayName,
                PhotoUrl = $"/task-tracker/users/{u.EntraId}/photo",
                PhotoBlobUri = u.PhotoBlobUri,
                UserPrincipalName = u.UserPrincipalName,
                JobTitle = u.JobTitle,
                Department = u.Department,
                OfficeLocation = u.OfficeLocation,
                LastSyncedUtc = u.LastSyncedUtc,
                CreatedUtc = u.CreatedUtc,
                ModifiedUtc = u.ModifiedUtc,
            }));
        }

        private static async Task<IResult> RefreshEntraUser(
            int id,
            IEntraUserService entraUserService)
        {
            var success = await entraUserService.RefreshUserFromGraphAsync(id);
            if (!success) return Results.NotFound();
            await entraUserService.SyncUserPhotoAsync(id);
            return Results.NoContent();
        }
    }
}
