using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Observatory.Endpoints;
using UnifiedPlatform.WebApi.Modules.Observatory.Security;
using UnifiedPlatform.WebApi.Modules.Observatory.Services;

namespace UnifiedPlatform.WebApi.Modules.Observatory;

public class Module : BaseModule
{
    public override string RootPath => "/observatory";
    public override string ModuleCode => "Observatory";
    public override string DisplayName => "Observatory";
    public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];
    public override void Configure(WebApplication app)
    {
        ObservatoryEndpoints.AddObservatoryEndpoints(app, this);
    }

    public override void Initialize(
        IHostApplicationBuilder builder,
        IConfigurationService configurationService,
        IModuleSecurityService moduleSecurityService)
    {
        base.Initialize(builder, configurationService, moduleSecurityService);

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(ObservatoryAuthorizationPolicies.ObservatoryUserVerification,
                policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name]));
            options.AddPolicy(ObservatoryAuthorizationPolicies.ObservatoryAdminVerification,
                policy => policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]));
        });

        builder.Services.AddScoped<IObservatoryActivityRepository, ObservatoryActivityRepository>();
        builder.Services.AddScoped<IObservatoryActivityService, ObservatoryActivityService>();
    }
}
