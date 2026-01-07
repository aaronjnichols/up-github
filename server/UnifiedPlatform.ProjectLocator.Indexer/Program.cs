using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Spectre.Console;
using Spectre.Console.Cli;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.ProjectLocator.Indexer.Commands;
using UnifiedPlatform.ProjectLocator.Indexer.Services;

namespace UnifiedPlatform.ProjectLocator.Indexer
{
    internal class Program
    {
        static int Main(string[] args)
        {
            var result = Run(args);

            if (result.IsFailure)
            {
                AnsiConsole.MarkupLine($"[red]Fatal error:[/] {result.Error.Description}");
                return 1;
            }

            return result.Value;
        }

        private static Result<int> Run(string[] args)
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

                string? apiKey = configuration["ApiKey"];
                string? apiUrl = configuration["ApiUrl"];

                if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(apiUrl))
                {
                    return Error.Internal("ApiKey and ApiUrl configuration values are missing or empty.");
                }

                var services = new ServiceCollection();
                services.AddSingleton<IConfigService>(new ConfigService(apiUrl: apiUrl, apiKey: apiKey));
                services.AddSingleton<IIndexService, IndexService>();

                var registrar = new TypeRegistrar(services);

                var app = new CommandApp(registrar);

                app.Configure(x =>
                {
                    x.AddBranch("config", config =>
                    {
                        config.AddCommand<ShowConfigCommand>("show")
                            .WithDescription("Gets the configuration for this computer.");
                    });

                    x.AddCommand<IndexCommand>("index");
                });

                return Result.Success(app.Run(args));
            }
            catch (Exception ex)
            {
                return Error.Internal(ex.Message);
            }
        }
    }
}
