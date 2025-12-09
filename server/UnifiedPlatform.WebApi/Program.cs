using Atwell.ProjectLocator.WebApi.Security;
using Dapper;
using Microsoft.AspNetCore.Authentication.Negotiate;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Azure;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.ProjectLocator.Models.Models;
using UnifiedPlatform.WebApi.Configuration;
using UnifiedPlatform.WebApi.CurrentUser.Services;
using UnifiedPlatform.WebApi.Feedback.Services;
using UnifiedPlatform.WebApi.Files.Services;
using UnifiedPlatform.WebApi.Logging.Services;
using UnifiedPlatform.WebApi.ProjectsByDay.Services;
using UnifiedPlatform.WebApi.PTO.Services;
using UnifiedPlatform.WebApi.TypeHandlers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
   .AddNegotiate();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IAuthorizationHandler, ApiKeyHandler>();
builder.Services.AddSingleton<IAuthorizationHandler, ApiKeyOrAdminHandler>();

string ptoAdminGroup = builder.Configuration.GetValue<string>("PTOAdminGroup")!;
string projectLocatorAdminGroup = builder.Configuration.GetValue<string>("ProjectLocatorAdminGroup") ?? "AHI\\Network Services";


builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("PTOAdminOnly", policy => policy.RequireRole(ptoAdminGroup));
    options.AddPolicy("ProjectLocatorAdminOrApiKey", policy => policy.Requirements.Add(new ProjectLocatorApiKeyOrAdminRequirement(projectLocatorAdminGroup)));
    options.AddPolicy("ProjectLocatorAdminOnly", policy => policy.RequireRole(projectLocatorAdminGroup));
    options.AddPolicy("ProjectLocatorApiKey", policy => policy.Requirements.Add(new ProjectLocatorApiKeyRequirement()));
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
     {
         var clientOrigins = builder.Configuration.GetSection("ClientOrigins").GetChildren().Select(x => x.Get<string>()).ToArray();

         policy.WithOrigins(clientOrigins!)
               .AllowAnyHeader()
               .AllowAnyMethod()
               .AllowCredentials();
     });
});

builder.Services.AddDbContext<ProjectLocatorDataContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("unifiedPlatformConnectionString")!);
});

builder.Services.AddSingleton<INavigationMenuService, NavigationMenuService>();
builder.Services.AddSingleton<IConfigurationService, ConfigurationService>();
builder.Services.AddSingleton<IEmployeesService, EmployeesService>();
builder.Services.AddSingleton<IRequestsService, RequestsService>();
builder.Services.AddSingleton<EmailService>();
builder.Services.AddSingleton<ILoggingService, LoggingService>();
builder.Services.AddSingleton<IVisionService, VisionService>();
builder.Services.AddSingleton<IFileService, FileService>();
builder.Services.AddSingleton<IFeedbackService, FeedbackService>();
builder.Services.AddSingleton<IUserService, GraphService>();
builder.Services.AddSingleton<IEmailService, GraphService>();
builder.Services.AddSingleton<ICalendarService, GraphService>();

string azureConnectionString = builder.Configuration.GetConnectionString("azureConnectionString")!;
builder.Services.AddAzureClients(clientBuilder =>
{
    clientBuilder.AddBlobServiceClient(azureConnectionString);
    clientBuilder.AddQueueServiceClient(azureConnectionString);
    clientBuilder.AddTableServiceClient(azureConnectionString);
});

builder.Services.Configure<FormOptions>(x =>
{
    x.MultipartBodyLengthLimit = 100 * 1024 * 1024;
});
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 100 * 1024 * 1024);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();

app.UseAuthentication();
app.UseAuthorization();

SqlMapper.AddTypeHandler(new SqlDateOnlyTypeHandler());

UnifiedPlatform.WebApi.CurrentUser.Endpoints.CurrentUserEndpoints.AddCurrentUserEndpoints(app);
UnifiedPlatform.WebApi.PTO.Endpoints.PTOEmployeeEndpoints.AddPTOEmployeeEndpoints(app);
UnifiedPlatform.WebApi.PTO.Endpoints.PTORequestEndpoints.AddPTORequestEndpoints(app);
UnifiedPlatform.WebApi.Logging.Endpoints.LoggingEndpoints.AddLoggingEndpoints(app);
UnifiedPlatform.WebApi.Feedback.Endpoints.FeedbackEndpoints.AddFeedbackEndpoints(app);
UnifiedPlatform.WebApi.ProjectsByDay.Endpoints.Endpoints.AddNewProjectsEndpoints(app);
UnifiedPlatform.WebApi.ProjectLocator.Endpoints.IndexServerEndpoints.AddIndexServerEndpoints(app);
UnifiedPlatform.WebApi.ProjectLocator.Endpoints.ServerEndpoints.AddServerEndpoints(app);
UnifiedPlatform.WebApi.ProjectLocator.Endpoints.ServerFolderEndpoints.AddServerFolderEndpoints(app);
UnifiedPlatform.WebApi.ProjectLocator.Endpoints.Search.AddSearchEndpoints(app);
UnifiedPlatform.WebApi.ProjectLocator.Endpoints.UserEndpoints.AddUserEndpoints(app, projectLocatorAdminGroup);

app.Run();

