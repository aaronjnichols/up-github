using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Security;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator
{
    public class ProjectFolderCreatorModule : IModule
    {
        public string RootPath => "/projectfoldercreator";

        private string projectFolderCreatorUserGroup = string.Empty;
        private string projectFolderCreatorAdminGroup = string.Empty;

        public void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService)
        {
            projectFolderCreatorUserGroup = configurationService.ProjectFolderCreatorConfig.UserGroup;
            projectFolderCreatorAdminGroup = configurationService.ProjectFolderCreatorConfig.AdminGroup;

            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorUserVerification,
                    policy => policy.RequireRole(projectFolderCreatorUserGroup));
                options.AddPolicy(ProjectFolderCreatorAuthorizationPolicies.ProjectFolderCreatorAdminVerification,
                    policy => policy.RequireRole(projectFolderCreatorAdminGroup));
            });

            builder.Services.AddScoped<Services.IProjectFolderCreatorService, Services.ProjectFolderCreatorService>();
            builder.Services.AddScoped<Services.IStandardService, Services.StandardService>();
            builder.Services.AddScoped<Services.IServerService, Services.ServerService>();
            builder.Services.AddScoped<Services.IOfficeService, Services.OfficeService>();
            builder.Services.AddScoped<Services.IFolderService, Services.FolderService>();
            builder.Services.AddScoped<Services.IFileService, Services.FileService>();
        }

        public void Configure(WebApplication app)
        {
            StandardEndpoints.AddStandardEndpoints(app);
            ServerEndpoints.AddServerEndpoints(app);
            OfficeEndpoints.AddOfficeEndpoints(app);
            FolderEndpoints.AddFolderEndpoints(app);
            FileEndpoints.AddFileEndpoints(app);
            ProjectFolders.AddProjectFolderEndpoints(app);
        }

        public void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims)
        {
            if (httpContextAccessor.HttpContext?.User.IsInRole(projectFolderCreatorUserGroup) == true)
            {
                claims.Add("PROJECT_FOLDER_CREATOR_USER");
            }

            if (httpContextAccessor.HttpContext?.User.IsInRole(projectFolderCreatorAdminGroup) == true)
            {
                claims.Add("PROJECT_FOLDER_CREATOR_ADMIN");
            }
        }
    }
}
