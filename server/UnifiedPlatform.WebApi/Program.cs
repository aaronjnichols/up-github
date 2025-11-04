using Dapper;
using Microsoft.AspNetCore.Authentication.Negotiate;
using UnifiedPlatform.WebApi.CurrentUser.Services;
using UnifiedPlatform.WebApi.Feedback.Services;
using UnifiedPlatform.WebApi.Feedback.Endpoints;
using UnifiedPlatform.WebApi.Logging.Services;
using UnifiedPlatform.WebApi.ProjectsByDay.Services;
using UnifiedPlatform.WebApi.PTO.Services;
using UnifiedPlatform.WebApi.Services;
using UnifiedPlatform.WebApi.TypeHandlers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
   .AddNegotiate();

string ptoAdminGroup = builder.Configuration.GetValue<string>("PTOAdminGroup")!;

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("PTOAdminOnly", policy => policy.RequireRole(ptoAdminGroup));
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

builder.Services.AddSingleton<INavigationMenuService, NavigationMenuService>();
builder.Services.AddSingleton<IConnectionStringsService, ConnectionStringsService>();
builder.Services.AddSingleton<IEmployeesService, EmployeesService>();
builder.Services.AddSingleton<IRequestsService, RequestsService>();
builder.Services.AddSingleton<ILoggingService, LoggingService>();
builder.Services.AddSingleton<IVisionService, VisionService>();
builder.Services.AddSingleton<IFeedbackService, FeedbackService>();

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

app.Run();

