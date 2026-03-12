using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator
{
    public class ProjectFolderCreatorModule : BaseModule
    {
        public override string RootPath => "/projectfoldercreator";

        public override string ModuleCode => "ProjectFolderCreator";

        public override string DisplayName => "Project Folder Creator";

        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.User, ModuleRoleType.Admin];

        public override void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification,
                    policy => policy.RequireRole(SecurityGroups[ModuleRoleType.User.Name].Concat(SecurityGroups[ModuleRoleType.Admin.Name])));
                options.AddPolicy(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification,
                    policy => policy.RequireRole(SecurityGroups[ModuleRoleType.Admin.Name]));
            });

            builder.Services.AddScoped<Services.IProjectFolderCreatorService, Services.ProjectFolderCreatorService>();
            builder.Services.AddScoped<Services.IStandardService, Services.StandardService>();
            builder.Services.AddScoped<Services.IServerService, Services.ServerService>();
            builder.Services.AddScoped<Services.IOfficeService, Services.OfficeService>();
            builder.Services.AddScoped<Services.IFolderService, Services.FolderService>();
            builder.Services.AddScoped<Services.IFileService, Services.FileService>();
        }

        public override void Configure(WebApplication app)
        {
            StandardEndpoints.AddStandardEndpoints(app);
            ServerEndpoints.AddServerEndpoints(app);
            OfficeEndpoints.AddOfficeEndpoints(app);
            FolderEndpoints.AddFolderEndpoints(app);
            FileEndpoints.AddFileEndpoints(app);
            ProjectFolders.AddProjectFolderEndpoints(app);
        }
    }
}
