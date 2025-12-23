using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.Security;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor
{
    public class Module : IModule
    {
        public string RootPath => "/document-processor";

        private string documentProcessorUserGroup = string.Empty;
        private string documentProcessorAdminGroup = string.Empty;

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            documentProcessorUserGroup = configurationService.DocumentProcessorConfig.UserGroup;
            documentProcessorAdminGroup = configurationService.DocumentProcessorConfig.AdminGroup;

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(DocumentProcessorAuthorizationPolicies.DocumentProcessorUserVerification,
                    policy => policy.RequireRole(documentProcessorUserGroup));
                options.AddPolicy(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification,
                    policy => policy.RequireRole(documentProcessorAdminGroup));
            });

            Services.ServiceRegistration.RegisterServices(builder.Services);
        }

        public void Configure(WebApplication app)
        {
            Endpoints.DocumentGroups.AddDocumentGroupEndpoints(app, this);
            Endpoints.DocumentSearch.AddDocumentSearchEndpoints(app, this);
        }

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {
            if (httpContextAccessor.HttpContext?.User.IsInRole(documentProcessorUserGroup) == true)
            {
                claims.Add("DOCUMENT_PROCESSOR_USER");
            }

            if (httpContextAccessor.HttpContext?.User.IsInRole(documentProcessorAdminGroup) == true)
            {
                claims.Add("DOCUMENT_PROCESSOR_ADMIN");
            }
        }
    }
}
