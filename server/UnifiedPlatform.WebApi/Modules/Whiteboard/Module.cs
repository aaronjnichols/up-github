using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.Whiteboard.Endpoints;
using UnifiedPlatform.WebApi.Modules.Whiteboard.Services;

namespace UnifiedPlatform.WebApi.Modules.Whiteboard;

public class Module : BaseModule
{
    public override string RootPath => "/whiteboard";

    public override string ModuleCode => "WHITEBOARD";

    public override string DisplayName => "Whiteboard";

    public override ModuleRoleType[] RoleTypes => [];

    public override void Configure(WebApplication app)
    {
        WhiteboardEndpoints.AddWhiteboardEndpoints(app, this);
    }

    public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
    {
        base.Initialize(builder, configurationService, moduleSecurityService);

        builder.Services.AddScoped<IWhiteboardService, WhiteboardService>();
        builder.Services.AddScoped<IUserSearchService, UserSearchService>();
    }
}
