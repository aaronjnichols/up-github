namespace UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;

public interface ICollectorTokenService
{
    string GenerateCollectorToken();
    string HashCollectorToken(string token);
    bool ValidateCollectorToken(string presentedToken, string? storedHash);
}
