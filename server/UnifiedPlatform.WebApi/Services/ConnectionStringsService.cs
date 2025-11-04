namespace UnifiedPlatform.WebApi.Services
{
    public class ConnectionStringsService : IConnectionStringsService
    {
        public required string BIConnectionString { get; init; }
        public required string VisionConnectionString { get; init; }
        public required string UnifiedPlatformConnectionString { get; set; }

        public ConnectionStringsService(IConfiguration config)
        {
            this.VisionConnectionString = config.GetConnectionString("visionConnectionString")!;
            this.BIConnectionString = config.GetConnectionString("biConnectionString")!;
            this.UnifiedPlatformConnectionString = config.GetConnectionString("unifiedPlatformConnectionString")!;
        }
    }
}
