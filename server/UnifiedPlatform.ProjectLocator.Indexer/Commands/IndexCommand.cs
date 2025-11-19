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
                        var indexServer = await _configService.GetIndexServer(indexServerName: null, cancellationToken);

                        if (indexServer == null)
                        {
                            AnsiConsole.MarkupLine($"Unable to load index server.");
                            return;
                        }

                        var searchClient = new OpenSearchClient(new Uri(settings.IndexUrl));

                        if (string.IsNullOrWhiteSpace(settings.IndexName))
                        {

                            foreach (var serverFolder in indexServer.ServerFolders)
                            {
                                var lastStartNeverFinished = serverFolder.LastScanStartedUtc.HasValue == false || serverFolder.LastScanFinishedUtc.HasValue && serverFolder.LastScanFinishedUtc < serverFolder.LastScanStartedUtc;
                                var minutesSinceLastScan = 0;

                                if (serverFolder.LastScanFinishedUtc.HasValue)
                                    minutesSinceLastScan = Convert.ToInt32(TimeSpan.FromMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - serverFolder.LastScanFinishedUtc.Value).TotalMinutes);

                                if (settings.Force == true || lastStartNeverFinished || minutesSinceLastScan >= serverFolder.MinutesBetweenScans)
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
            await _configService.UpdateServerFolder(serverFolder, cancellationToken);
            AnsiConsole.MarkupLine($"[grey]{DateTime.Now}[/] - Indexing [blue]{serverFolder.IndexName}[/]");

            _indexService.Index(new IndexServiceOptions
            {
                ServerFolder = serverFolder,
                SearchClient = searchClient,
                IncludeFiles = settings.IncludeFiles == true,
                LogLevel = settings.LogLevel
            });

            serverFolder.LastScanFinishedUtc = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            await _configService.UpdateServerFolder(serverFolder, cancellationToken);
            AnsiConsole.MarkupLine($"[grey]{DateTime.Now}[/] - Indexed [blue]{serverFolder.IndexName}[/]");
        }
    }
}
