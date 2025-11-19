namespace UnifiedPlatform.WebApi.Services
{
    public class ConnectionStringsService : IConnectionStringsService
    {
        public required string AzureConnectionString { get; init; }
        public required string BIConnectionString { get; init; }
        public required string UnifiedPlatformConnectionString { get; init; }
        public required string VisionConnectionString { get; init; }

        public ConnectionStringsService(IConfiguration config)
        {
            this.AzureConnectionString = config.GetConnectionString("azureConnectionString")!;
            this.BIConnectionString = config.GetConnectionString("biConnectionString")!;
            this.UnifiedPlatformConnectionString = config.GetConnectionString("unifiedPlatformConnectionString")!;
            this.VisionConnectionString = config.GetConnectionString("visionConnectionString")!;
        }
    }
}
