using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints
{
    public static class UserPhotoEndpoints
    {
        public static void AddUserPhotoEndpoints(this WebApplication app, IModule module)
        {
            var group = app.MapGroup(module.RootPath).WithTags("UserPhoto");

            group.MapGet("/users/{entraId}/photo", async (
                string entraId,
                IEntraUserService entraUserService,
                IFileService fileService,
                IGraphServiceClientWrapper graphClientWrapper,
                IConfigurationService config) =>
            {
                var user = await entraUserService.GetUserByEntraIdAsync(entraId);

                if (user?.PhotoBlobUri != null)
                {
                    try
                    {
                        // Download from blob storage
                        var photo = await fileService.DownloadAttachment(
                            config.EntraUserConfig.PhotoContainerName,
                            user.Id);

                        if (photo?.Bytes != null)
                        {
                            return Results.File(photo.Bytes.ToArray(), photo.ContentType);
                        }
                    }
                    catch
                    {
                        // Fallback to Graph if blob storage fails
                    }
                }

                // Fallback to Microsoft Graph directly if not in DB or blob fails
                try
                {
                    var photoStream = await graphClientWrapper.Client.Users[entraId].Photo.Content.GetAsync();
                    if (photoStream != null)
                    {
                        using var ms = new MemoryStream();
                        await photoStream.CopyToAsync(ms);
                        return Results.File(ms.ToArray(), "image/jpeg");
                    }
                }
                catch
                {
                    // Photo not found in Graph either
                }

                return Results.NotFound();
            }).WithName("GetUserPhoto");

            group.MapPost("/users/{entraId}/photo/sync", async (
                string entraId,
                IEntraUserService entraUserService) =>
            {
                var user = await entraUserService.GetUserByEntraIdAsync(entraId);
                if (user == null) return Results.NotFound();
                await entraUserService.SyncUserPhotoAsync(user.Id);
                return Results.NoContent();
            }).WithName("SyncUserPhoto");
        }
    }
}
