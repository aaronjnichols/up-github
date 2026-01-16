using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.WebApi.Modules
{
    public interface IModule
    {
        /// <summary>
        /// The root path for the module's endpoints.
        /// </summary>
        string RootPath { get; }

        /// <summary>
        /// The unique code identifying the module.
        /// </summary>
        string ModuleCode { get; }

        /// <summary>
        /// The human-readable name of the module.
        /// </summary>
        string DisplayName { get; }

        /// <summary>
        /// The role types defined by this module.
        /// </summary>
        ModuleRoleType[] RoleTypes { get; }

        /// <summary>
        /// Initialize the module with the application builder and configuration service.
        /// </summary>
        /// <param name="builder">The application builder.</param>
        /// <param name="configurationService">The configuration service.</param>
        /// <param name="moduleSecurityService">The module security service.</param>
        void Initialize(IHostApplicationBuilder builder, IConfigurationService configurationService, IModuleSecurityService moduleSecurityService);

        /// <summary>
        /// Configure the module with the web application.
        /// </summary>
        /// <param name="app">The web application.</param>
        void Configure(WebApplication app);
    }
}
