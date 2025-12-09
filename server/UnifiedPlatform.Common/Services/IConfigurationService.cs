namespace UnifiedPlatform.Common.Services
{
    public interface IConfigurationService
    {
        string AzureConnectionString { get; }
        string BIConnectionString { get; }
        string UnifiedPlatformConnectionString { get; }
        string VisionConnectionString { get; }
        string MicrosoftGraphAppId { get; }
        string MicrosoftGraphClientSecret { get; }
        string MicrosoftGraphTenantId { get; }
    }
}
