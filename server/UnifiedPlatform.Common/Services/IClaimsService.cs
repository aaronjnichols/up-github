namespace UnifiedPlatform.Common.Services;

public interface IClaimsService
{
    Task<List<string>> GetClaimsForUserAsync(string username);
    Task<bool> HasClaimAsync(string username, string claimValue);
    void InvalidateCache(string username);
    void InvalidateAllCache();
}
