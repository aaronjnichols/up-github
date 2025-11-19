namespace UnifiedPlatform.WebApi.Services
{
    public interface IConnectionStringsService
    {
        string AzureConnectionString { get; }
        string BIConnectionString { get; }
        string UnifiedPlatformConnectionString { get; }
        string VisionConnectionString { get; }
    }
}
