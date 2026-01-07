using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Endpoints;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Security;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Services;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment;

public class Module : BaseModule
{
    public override string RootPath => "/softwaredeployment";
    public override string ModuleCode => "SoftwareDeployment";
    public override string DisplayName => "Software Deployment";
    public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User];

    public override void Initialize(
        IHostApplicationBuilder builder,
        IConfigurationService configurationService,
        IModuleSecurityService moduleSecurityService)
    {
        base.Initialize(builder, configurationService, moduleSecurityService);

        builder.Services.AddHttpClient<IPDQConnectService, PDQConnectService>();
        builder.Services.AddScoped<ISoftwareDeploymentService, SoftwareDeploymentService>();

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(SoftwareDeploymentAuthorizationPolicies.SoftwareDeploymentUserVerification,
                policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name]));
        });
    }

    public override void Configure(WebApplication app)
    {
        DeploymentEndpoints.AddDeploymentEndpoints(app, this);
        PackageEndpoints.AddPackageEndpoints(app, this);
    }
}
