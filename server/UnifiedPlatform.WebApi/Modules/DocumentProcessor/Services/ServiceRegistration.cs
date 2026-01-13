namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services
{
    public static class ServiceRegistration
    {
        public static void RegisterServices(this IServiceCollection services)
        {
            services.AddScoped<IDocumentGroupService, DocumentGroupService>();
            services.AddScoped<IDocumentGroupSecurityService, DocumentGroupSecurityService>();
            services.AddScoped<IDocumentSearchService, DocumentSearchService>();
            services.AddScoped<IDocumentSummaryService, DocumentSummaryService>();
            services.AddScoped<IEmbeddingService, EmbeddingService>();
        }
    }
}
