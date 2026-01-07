using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Spectre.Console;
using Spectre.Console.Cli;
using UnifiedPlatform.ProjectLocator.Indexer.Services;


namespace UnifiedPlatform.ProjectLocator.Indexer.Commands
{
    internal class ShowConfigCommand : AsyncCommand<ShowConfigCommand.Settings>
    {
        public class Settings : CommandSettings
        {
            [CommandOption("-n|--name")]
            [Description("The name of the index server")]
            public string? IndexServerName { get; set; }
        }

        private readonly IConfigService _configService;

        public ShowConfigCommand(IConfigService configService)
        {
            _configService = configService;
        }

        public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
        {
            try
            {
                await AnsiConsole.Status()
                    .Spinner(Spinner.Known.Dots9)
                    .StartAsync("Loading Configuration...", async ctx =>
                    {
                        AnsiConsole.MarkupLine("Making request to server");
                        var indexServerResult = await _configService.GetIndexServer(settings.IndexServerName, cancellationToken);

                        if (indexServerResult.IsSuccess)
                        {
                            var indexServer = indexServerResult.Value;
                            var table = new Table();
                            table.ShowRowSeparators = true;
                            table.Title = new TableTitle($"{indexServer.Name} - {indexServer.Description}");
                            table.AddColumns("Server", "Absolute Path", "Alias", "Index Name", "Hours Between Scans", "Last Scan Start", "Last Scan Finish");

                            foreach (var serverFolder in indexServer.ServerFolders.Where(x => x.Server != null && !string.IsNullOrWhiteSpace(x.Server.Name)).OrderBy(x => x.Server!.Name).ThenBy(x => x.AbsolutePath))
                            {
                                var lastScanStart = serverFolder.LastScanStartedUtc.HasValue ? DateTimeOffset.FromUnixTimeMilliseconds(serverFolder.LastScanStartedUtc.Value).ToLocalTime().ToString() : "Never";
                                var lastScanFinish = serverFolder.LastScanFinishedUtc.HasValue ? DateTimeOffset.FromUnixTimeMilliseconds(serverFolder.LastScanFinishedUtc.Value).ToLocalTime().ToString() : "Never";

                                table.AddRow(serverFolder.Server!.Name, serverFolder.AbsolutePath, serverFolder.PathAlias, serverFolder.IndexName, TimeSpan.FromMinutes(serverFolder.MinutesBetweenScans).TotalHours.ToString(), lastScanStart, lastScanFinish);
                            }

                            AnsiConsole.Write(table);
                        }
                        else
                        {
                            AnsiConsole.MarkupLine($"[red]Unable to load index server: {indexServerResult.Error.Description}[/]");
                        }
                    });

                return 0;
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
                return 1;
            }
        }
    }
}
