using Microsoft.Graph;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker.Services
{
    public interface IUserPhotoService
    {
        Task<byte[]?> GetUserPhotoAsync(string userId);
    }

    public class UserPhotoService : IUserPhotoService
    {
        private readonly GraphServiceClient _graphClient;

        public UserPhotoService(IGraphServiceClientWrapper graphClientWrapper)
        {
            _graphClient = graphClientWrapper.Client;
        }

        public async Task<byte[]?> GetUserPhotoAsync(string userId)
        {
            try
            {
                var photoStream = await _graphClient.Users[userId].Photo.Content.GetAsync();
                if (photoStream == null) return null;

                using var memoryStream = new MemoryStream();
                await photoStream.CopyToAsync(memoryStream);
                return memoryStream.ToArray();
            }
            catch
            {
                return null;
            }
        }
    }
}
