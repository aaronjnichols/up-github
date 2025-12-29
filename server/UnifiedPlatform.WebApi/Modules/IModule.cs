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

        /// <summary>
        /// Updates the claims the current HTTP context user has pertaining to this module.
        /// </summary>
        /// <remarks>This method updates the claims in the current HTTP context.
        /// The changes apply only for the lifetime of the current request and do not persist beyond it.</remarks>
        /// <param name="httpContextAccessor">The HTTP context accessor used to retrieve the current HTTP context. Cannot be null.</param>
        /// <param name="claims">A list of claims to update. Cannot be null or contain null or empty strings.</param>
        void AddClaims(IHttpContextAccessor httpContextAccessor, List<string> claims);
    }
}
