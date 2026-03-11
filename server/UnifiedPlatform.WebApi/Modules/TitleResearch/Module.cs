using UnifiedPlatform.Common.Services;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Services;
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
        builder.Services.AddScoped<ITitleResearchPromptsService, TitleResearchPromptsService>();
        builder.Services.AddScoped<ITitleResearchRequestsService, TitleResearchRequestsService>();
        builder.Services.AddSingleton<IRunsheetExporter, RunsheetExporter>();
    }

    public override void Configure(WebApplication app)
    {
        TitleResearchPromptEndpoints.AddTitleResearchPromptEndpoints(app, this);
        TitleResearchRequestEndpoints.AddTitleResearchRequestEndpoints(app, this);
    }
}
