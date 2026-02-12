using UnifiedPlatform.Models.dboSchema;

namespace UnifiedPlatform.Common.Services;

public interface IEntraUserService
{
    Task<EntraUser> GetOrCreateUserAsync(string entraId, string email, string displayName);
    Task<EntraUser?> GetUserByEntraIdAsync(string entraId);
    Task<EntraUser?> GetUserByIdAsync(int id);
    Task<EntraUser?> GetUserByEmailAsync(string email);
    Task RefreshUserFromGraphAsync(int userId);
    Task<IEnumerable<EntraUser>> GetUsersByIdsAsync(IEnumerable<int> ids);
    Task SyncUserPhotoAsync(int userId);
}
