using Microsoft.AspNetCore.Authorization;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Endpoints;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Security;
using UnifiedPlatform.WebApi.Modules.NetworkMonitor.Services;

namespace UnifiedPlatform.WebApi.Modules.NetworkMonitor;

public class Module : BaseModule
{
    public override string RootPath => "/network-monitor";

    public override string ModuleCode => "NetworkMonitor";

    public override string DisplayName => "Network Monitor";

    public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

    public override void Initialize(
        IHostApplicationBuilder builder,
        IConfigurationService configurationService,
        IModuleSecurityService moduleSecurityService)
    {
        base.Initialize(builder, configurationService, moduleSecurityService);

        builder.Services.AddScoped<IAuthorizationHandler, NetworkMonitorBootstrapKeyHandler>();

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(
                NetworkMonitorAuthorizationPolicies.NetworkMonitorUserVerification,
                policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name].Concat(SecurityGroups[ModuleRoleType.Admin.Name])));
            options.AddPolicy(
                NetworkMonitorAuthorizationPolicies.NetworkMonitorAdminVerification,
                policy => policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]));
            options.AddPolicy(
                NetworkMonitorAuthorizationPolicies.NetworkMonitorBootstrapKey,
                policy => policy.Requirements.Add(new NetworkMonitorBootstrapKeyRequirement()));
        });

        builder.Services.AddScoped<INetworkMonitorCollectorService, NetworkMonitorCollectorService>();
        builder.Services.AddSingleton<ICollectorTokenService, CollectorTokenService>();
    }

    public override void Configure(WebApplication app)
    {
        var configurationService = app.Services.GetRequiredService<IConfigurationService>();
        CollectorEndpoints.AddCollectorEndpoints(app, this, configurationService.NetworkMonitorConfig.CollectorEndpointsEnabled);
    }
}
