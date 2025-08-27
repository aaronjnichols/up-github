using Microsoft.AspNetCore.Authentication.Negotiate;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddAuthentication(NegotiateDefaults.AuthenticationScheme)
   .AddNegotiate();

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddCors(options =>
{
   options.AddDefaultPolicy(policy =>
    {
        var clientOrigins = builder.Configuration.GetSection("ClientOrigins").GetChildren().Select(x=>x.Get<string>()).ToArray();

        policy.WithOrigins(clientOrigins!)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();

UnifiedPlatform.WebApi.CurrentUser.Endpoints.CurrentUserEndpoints.AddCurrentUserEndpoints(app);

app.Run();

