using System;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using OpenSearch.Client;
using Spectre.Console;
using Spectre.Console.Cli;
using UnifiedPlatform.ProjectLocator.Common.ViewModels;
using UnifiedPlatform.ProjectLocator.Indexer.Services;

namespace UnifiedPlatform.ProjectLocator.Indexer.Commands
{
    internal class IndexCommand : AsyncCommand<IndexCommand.Settings>
    {
        public class Settings : CommandSettings
        {
            [CommandOption("-i|--index-name")]
            [Description("The name of the index to rebuild.")]
            public string? IndexName { get; set; }

            [CommandOption("-u|--url")]
            [Description("The URL of the OpenSearch Server")]
            [DefaultValue("http://localhost:9200")]
            public required string IndexUrl { get; set; }

            [CommandOption("-f|--files")]
            [Description("Whether or not to also index files")]
            public bool? IncludeFiles { get; set; }

            [CommandOption("--force")]
            [Description("Whether or not to force a reindex, regardless of time between scans")]
            public bool? Force { get; set; }

            [CommandOption("-l|--log-level <LEVEL>")]
            [DefaultValue(Logging.LogLevel.Info)]
            [Description("The logging level")]
            public Logging.LogLevel LogLevel { get; set; }
        }

        private readonly IConfigService _configService;
        private readonly IIndexService _indexService;

        public IndexCommand(
            IConfigService configService,
            IIndexService indexService
        )
        {
            _configService = configService;
            _indexService = indexService;
        }

        public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
        {
            try
            {
                await AnsiConsole.Status()
                    .Spinner(Spinner.Known.BouncingBar)
                    .StartAsync($"Indexing {settings.IndexName}", async ctx =>
                    {
                        var indexServerResult = await _configService.GetIndexServer(indexServerName: null, cancellationToken);

                        if (indexServerResult.IsFailure)
                        {
                            AnsiConsole.MarkupLine($"[red]Unable to load index server: {indexServerResult.Error.Description}[/]");
                            return;
                        }

                        var indexServer = indexServerResult.Value;

                        var searchClient = new OpenSearchClient(new Uri(settings.IndexUrl));

                        if (string.IsNullOrWhiteSpace(settings.IndexName))
                        {

                            foreach (var serverFolder in indexServer.ServerFolders)
                            {
                                var lastStartNeverFinished = serverFolder.LastScanStartedUtc.HasValue == false || serverFolder.LastScanFinishedUtc.HasValue && serverFolder.LastScanFinishedUtc < serverFolder.LastScanStartedUtc;
                                var minutesSinceLastScan = 0;

                                if (serverFolder.LastScanStartedUtc.HasValue)
                                    minutesSinceLastScan = Convert.ToInt32(TimeSpan.FromMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - serverFolder.LastScanStartedUtc.Value).TotalMinutes);

                                var bufferMinutes = 15;
                                var isDueForScan = minutesSinceLastScan >= serverFolder.MinutesBetweenScans - bufferMinutes;

                                if (settings.Force == true || lastStartNeverFinished || isDueForScan)
                                {
                                    await IndexServerFolder(serverFolder, searchClient, settings);
                                }
                                else
                                {
                                    AnsiConsole.MarkupLine($"Skipping index of [blue]{serverFolder.IndexName}[/]. [yellow]{minutesSinceLastScan}[/] minutes since last scan");
                                }
                            }
                        }
                        else
                        {
                            var serverFolder = indexServer.ServerFolders.Where(x => string.Equals(x.IndexName, settings.IndexName, StringComparison.OrdinalIgnoreCase)).FirstOrDefault();

                            if (serverFolder == null)
                            {
                                AnsiConsole.MarkupLine($"Unable to find server folder with index name [blue]{settings.IndexName}[/]");
                                return;
                            }

                            await IndexServerFolder(serverFolder, searchClient, settings);
                        }

                        AnsiConsole.MarkupLine($"[green]Indexing Done[/]");
                        AnsiConsole.MarkupLine("Done");
                    });

                return 0;
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
                return 1;
            }
        }

        private async Task IndexServerFolder(ServerFolderExpandedViewModel serverFolder, IOpenSearchClient searchClient, Settings settings, CancellationToken cancellationToken = default)
        {
            serverFolder.LastScanStartedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var startUpdateResult = await _configService.UpdateServerFolder(serverFolder, cancellationToken);

            if (startUpdateResult.IsFailure)
            {
                AnsiConsole.MarkupLine($"[red]Warning: Failed to update scan start time for {serverFolder.IndexName}: {startUpdateResult.Error.Description}[/]");
            }

            AnsiConsole.MarkupLine($"[grey]{DateTime.Now}[/] - Indexing [blue]{serverFolder.IndexName}[/]");

            var result = _indexService.Index(new IndexServiceOptions
            {
                ServerFolder = serverFolder,
                SearchClient = searchClient,
                IncludeFiles = settings.IncludeFiles == true,
                LogLevel = settings.LogLevel
            });

            if (result.IsFailure)
            {
                AnsiConsole.MarkupLine($"[red]Failed to index {serverFolder.IndexName}: {result.Error.Description}[/]");
                return;
            }

            serverFolder.LastScanFinishedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var finishUpdateResult = await _configService.UpdateServerFolder(serverFolder, cancellationToken);

            if (finishUpdateResult.IsFailure)
            {
                AnsiConsole.MarkupLine($"[red]Warning: Failed to update scan finish time for {serverFolder.IndexName}: {finishUpdateResult.Error.Description}[/]");
            }

            AnsiConsole.MarkupLine($"[grey]{DateTime.Now}[/] - Indexed [blue]{serverFolder.IndexName}[/]");
        }
    }
}
