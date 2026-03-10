using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Security;
using UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch;

public class Module : BaseModule
{
    public override string RootPath => "/titleresearch";
    public override string ModuleCode => "TitleResearch";
    public override string DisplayName => "Title Research";
    public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

    public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
    {
        base.Initialize(builder, configurationService, moduleSecurityService);

        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(
                TitleResearchAuthorizationPolicies.TitleResearchAdmin,
                policy => policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]));
            options.AddPolicy(
                TitleResearchAuthorizationPolicies.TitleResearchUser,
                policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name].Concat(SecurityGroups[ModuleRoleType.Admin.Name])));
        });

        builder.Services.AddScoped<ITitleResearchBlobStorage, TitleResearchBlobStorage>();
        builder.Services.AddScoped<ITitleResearchRequestsService, TitleResearchRequestsService>();
    }

    public override void Configure(WebApplication app)
    {
        TitleResearchRequestEndpoints.AddTitleResearchRequestEndpoints(app, this);
    }
}
