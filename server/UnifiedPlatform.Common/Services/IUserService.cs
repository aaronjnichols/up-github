namespace UnifiedPlatform.Common.Services
{
    public interface IUserService
    {
        Task<string?> GetUserIdAsync(string username);
    }
}
