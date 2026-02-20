using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;
using Spectre.Console.Cli;
using UnifiedPlatform.Data.Compare.Commands;
using UnifiedPlatform.Data.Compare.Infrastructure;
using UnifiedPlatform.Data.Compare.Models;
using UnifiedPlatform.Data.Compare.Services;

namespace UnifiedPlatform.Data.Compare
{
    internal class Program
    {
        static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = System.Text.Encoding.UTF8;
                Console.InputEncoding = System.Text.Encoding.UTF8;

                var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Production";

                var configuration = new ConfigurationBuilder()
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                    .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: false)
                    .Build();

                var settings = configuration.Get<AppSettings>()
                    ?? throw new InvalidOperationException("Failed to load appsettings.json.");

                var services = new ServiceCollection();
                services.AddSingleton(settings);
                services.AddSingleton<IDacpacBuilder, DacpacBuilder>();
                services.AddSingleton<ISqlPackageService, SqlPackageService>();
                services.AddSingleton<IDeployReportParser, DeployReportParser>();

                var registrar = new TypeRegistrar(services);
                var app = new CommandApp<CompareCommand>(registrar);

                app.Configure(config =>
                {
                    config.SetApplicationName("data-compare");
                    config.SetApplicationVersion("1.0.0");
                    config.ValidateExamples();
                });

                return app.Run(args);
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red bold]Fatal error:[/] {Markup.Escape(ex.Message)}");
                return 1;
            }
        }
    }
}
