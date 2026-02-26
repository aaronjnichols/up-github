using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Endpoints;
using UnifiedPlatform.WebApi.Modules.TaskTracker.Services;

namespace UnifiedPlatform.WebApi.Modules.TaskTracker
{
    public class Module : BaseModule
    {
        public override string RootPath => "/task-tracker";
        public override string ModuleCode => "TaskTracker";
        public override string DisplayName => "Task Tracker";
        public override ModuleRoleType[] RoleTypes => [ModuleRoleType.Admin];

        public override void Configure(WebApplication app)
        {
            TaskEndpoints.AddTaskEndpoints(app, this);
            ProjectEndpoints.AddProjectEndpoints(app, this);
            TagEndpoints.AddTagEndpoints(app, this);
            UserSearchEndpoints.AddUserSearchEndpoints(app, this);
            UserPhotoEndpoints.AddUserPhotoEndpoints(app, this);
            CustomFieldEndpoints.AddCustomFieldEndpoints(app, this);
            StatusEndpoints.AddStatusEndpoints(app, this);
            TaskListColumnEndpoints.AddTaskListColumnEndpoints(app, this);
            ProjectTemplateEndpoints.AddProjectTemplateEndpoints(app, this);
            UserSettingsEndpoints.AddUserSettingsEndpoints(app, this);
            VisionEmployeesEndpoints.AddVisionEmployeesEndpoints(app, this);
            CommentEndpoints.AddCommentEndpoints(app, this);
        }

        public override void Initialize(
            IHostApplicationBuilder builder,
            IConfigurationService configurationService,
            IModuleSecurityService moduleSecurityService)
        {
            base.Initialize(builder, configurationService, moduleSecurityService);

            builder.Services.AddScoped<ITaskService, TaskService>();
            builder.Services.AddScoped<IProjectService, ProjectService>();
            builder.Services.AddScoped<ITagService, TagService>();
            builder.Services.AddScoped<IUserSearchService, UserSearchService>();
            builder.Services.AddScoped<IUserPhotoService, UserPhotoService>();
            builder.Services.AddScoped<ICustomFieldService, CustomFieldService>();
            builder.Services.AddScoped<IStatusService, StatusService>();
            builder.Services.AddScoped<ITaskListColumnService, TaskListColumnService>();
            builder.Services.AddScoped<IProjectTemplateService, ProjectTemplateService>();
            builder.Services.AddScoped<IUserSettingsService, UserSettingsService>();
            builder.Services.AddScoped<ITaskTrackerNotificationService, TaskTrackerNotificationService>();
            builder.Services.AddScoped<ICommentService, CommentService>();
        }
    }
}
