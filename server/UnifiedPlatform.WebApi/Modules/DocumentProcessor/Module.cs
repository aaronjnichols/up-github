using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.Security;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor
{
    public class Module : BaseModule
    {
        public override string RootPath => "/document-processor";

        public override string ModuleCode => "DocumentProcessor";

        public override string DisplayName => "Document Processor";

        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(DocumentProcessorAuthorizationPolicies.DocumentProcessorUserVerification,
                    policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name].Concat(SecurityGroups[ModuleRoleType.Admin.Name])));
                options.AddPolicy(DocumentProcessorAuthorizationPolicies.DocumentProcessorAdminVerification,
                    policy => policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]));
            });

            Services.ServiceRegistration.RegisterServices(builder.Services);
        }

        public override void Configure(WebApplication app)
        {
            Endpoints.DocumentGroups.AddDocumentGroupEndpoints(app, this);
            Endpoints.DocumentGroupSecurity.AddDocumentGroupSecurityEndpoints(app, this);
            Endpoints.DocumentSearch.AddDocumentSearchEndpoints(app, this);
        }
    }
}
