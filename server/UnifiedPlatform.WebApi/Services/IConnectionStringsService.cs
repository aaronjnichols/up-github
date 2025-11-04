namespace UnifiedPlatform.WebApi.Services
{
    public interface IConnectionStringsService
    {
        string VisionConnectionString { get; }
        string BIConnectionString { get; }
        string UnifiedPlatformConnectionString { get; }
    }
}
