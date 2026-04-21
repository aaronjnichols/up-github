using System.Security.Cryptography;
using System.Text;

namespace UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;

public class CollectorTokenService : ICollectorTokenService
{
    private const int TokenByteLength = 32;

    public string GenerateCollectorToken()
    {
        var tokenBytes = new byte[TokenByteLength];
        using (var rng = RandomNumberGenerator.Create())
        {
            rng.GetBytes(tokenBytes);
        }

        return Convert.ToHexString(tokenBytes).ToLowerInvariant();
    }

    public string HashCollectorToken(string token)
    {
        using var sha256 = SHA256.Create();
        var tokenBytes = Encoding.UTF8.GetBytes(token);
        var hashBytes = sha256.ComputeHash(tokenBytes);
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    public bool ValidateCollectorToken(string presentedToken, string? storedHash)
    {
        if (string.IsNullOrEmpty(storedHash))
        {
            return false;
        }

        var presentedHash = HashCollectorToken(presentedToken);
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(presentedHash),
            Encoding.UTF8.GetBytes(storedHash));
    }
}
