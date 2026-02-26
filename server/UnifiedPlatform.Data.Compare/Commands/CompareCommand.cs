using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Spectre.Console;
using Spectre.Console.Cli;
using UnifiedPlatform.Data.Compare.Models;
using UnifiedPlatform.Data.Compare.Services;

namespace UnifiedPlatform.Data.Compare.Commands
{
    internal sealed class CompareCommandSettings : CommandSettings
    {
        [CommandOption("--apply")]
        public bool Apply { get; init; }
    }

    internal sealed class CompareCommand : AsyncCommand<CompareCommandSettings>
    {
        private static readonly bool IsInteractiveConsole = DetectInteractiveConsole();
        private readonly AppSettings _settings;
        private readonly IDacpacBuilder _dacpacBuilder;
        private readonly ISqlPackageService _sqlPackageService;
        private readonly IDeployReportParser _reportParser;

        public CompareCommand(
            AppSettings settings,
            IDacpacBuilder dacpacBuilder,
            ISqlPackageService sqlPackageService,
            IDeployReportParser reportParser)
        {
            _settings = settings;
            _dacpacBuilder = dacpacBuilder;
            _sqlPackageService = sqlPackageService;
            _reportParser = reportParser;
        }

        public override async Task<int> ExecuteAsync(CommandContext context, CompareCommandSettings settings, CancellationToken cancellationToken)
        {
            RenderHeader();

            if (!ValidateConfiguration())
            {
                return 1;
            }

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            Console.CancelKeyPress += (_, e) =>
            {
                e.Cancel = true;
                cts.Cancel();
            };

            try
            {
                var dacpacPath = await BuildDacpacAsync(cts.Token);
                if (dacpacPath is null)
                {
                    return 1;
                }

                var reportPath = await GenerateReportAsync(dacpacPath, cts.Token);
                if (reportPath is null)
                {
                    return 1;
                }

                var changes = ParseReport(reportPath);
                CleanupTempFile(reportPath);

                if (changes.Count == 0)
                {
                    RenderNoChanges();
                    return 0;
                }

                RenderChanges(changes);

                var confirmed = ConfirmDeploy(changes, settings.Apply);
                if (!confirmed)
                {
                    AnsiConsole.MarkupLine("\n[grey]Aborted. No changes were made.[/]");
                    return 0;
                }

                await DeployAsync(dacpacPath, cts.Token);
                return 0;
            }
            catch (OperationCanceledException)
            {
                AnsiConsole.MarkupLine("\n[yellow]Operation cancelled.[/]");
                return 1;
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"\n[red bold]Error:[/] {Markup.Escape(ex.Message)}");
                return 1;
            }
        }

        private void RenderHeader()
        {
            if (IsInteractiveConsole)
            {
                AnsiConsole.Clear();
            }

            var rule = new Rule("[bold steelblue1]UnifiedPlatform Database Schema Compare[/]")
            {
                Justification = Justify.Left
            };
            AnsiConsole.Write(rule);
            AnsiConsole.WriteLine();

            var table = new Table()
                .Border(TableBorder.None)
                .HideHeaders()
                .AddColumn(new TableColumn(string.Empty).Width(18))
                .AddColumn(new TableColumn(string.Empty));

            table.AddRow("[grey]Target database[/]", $"[white]{Markup.Escape(MaskPassword(_settings.ConnectionStrings.LocalDatabase))}[/]");
            table.AddRow("[grey]SQL project[/]", $"[white]{Markup.Escape(_settings.DataProject.SqlProjPath)}[/]");

            AnsiConsole.Write(table);
            AnsiConsole.WriteLine();
        }

        private bool ValidateConfiguration()
        {
            if (string.IsNullOrWhiteSpace(_settings.ConnectionStrings.LocalDatabase))
            {
                AnsiConsole.MarkupLine("[red]ConnectionStrings:LocalDatabase is not configured in appsettings.json.[/]");
                return false;
            }

            if (string.IsNullOrWhiteSpace(_settings.DataProject.SqlProjPath))
            {
                AnsiConsole.MarkupLine("[red]DataProject:SqlProjPath is not configured in appsettings.json.[/]");
                return false;
            }

            return true;
        }

        private async Task<string?> BuildDacpacAsync(CancellationToken cancellationToken)
        {
            string? dacpacPath = null;

            await RunWithStatusAsync(
                statusMessage: "Building DACPAC...",
                statusStyle: "steelblue1",
                work: async progress =>
                {
                    dacpacPath = await _dacpacBuilder.BuildAsync(progress, cancellationToken);
                });

            AnsiConsole.MarkupLine($"[green]✓[/] DACPAC built successfully.");
            return dacpacPath;
        }

        private async Task<string?> GenerateReportAsync(string dacpacPath, CancellationToken cancellationToken)
        {
            string? reportPath = null;

            await RunWithStatusAsync(
                statusMessage: "Comparing schemas...",
                statusStyle: "steelblue1",
                work: async progress =>
                {
                    reportPath = await _sqlPackageService.GenerateDeployReportAsync(
                        dacpacPath,
                        _settings.ConnectionStrings.LocalDatabase,
                        progress,
                        cancellationToken);
                });

            AnsiConsole.MarkupLine($"[green]✓[/] Schema comparison complete.");
            return reportPath;
        }

        private IReadOnlyList<SchemaChange> ParseReport(string reportPath)
        {
            return _reportParser.Parse(reportPath);
        }

        private static void CleanupTempFile(string path)
        {
            try { File.Delete(path); } catch { }
        }

        private static void RenderNoChanges()
        {
            AnsiConsole.WriteLine();
            var panel = new Panel("[green bold]Your database is up to date.[/]\nNo schema changes were detected.")
            {
                Border = BoxBorder.Rounded,
                Padding = new Padding(2, 1)
            };
            AnsiConsole.Write(panel);
        }

        private static void RenderChanges(IReadOnlyList<SchemaChange> changes)
        {
            AnsiConsole.WriteLine();

            var dataLossCount = changes.Count(c => c.CausesDataLoss);
            var dropCount = changes.Count(c => c.ChangeType == ChangeType.Drop);
            var createCount = changes.Count(c => c.ChangeType == ChangeType.Create);
            var alterCount = changes.Count(c => c.ChangeType == ChangeType.Alter);

            var summaryTable = new Table()
                .Border(TableBorder.None)
                .HideHeaders()
                .AddColumn(new TableColumn(string.Empty))
                .AddColumn(new TableColumn(string.Empty));

            summaryTable.AddRow("[green]Creates[/]", $"[green bold]{createCount}[/]");
            summaryTable.AddRow("[yellow]Alters[/]", $"[yellow bold]{alterCount}[/]");
            summaryTable.AddRow("[red]Drops[/]", $"[red bold]{dropCount}[/]");

            if (dataLossCount > 0)
            {
                summaryTable.AddRow("[red bold]Data Loss[/]", $"[red bold]{dataLossCount} object(s)[/]");
            }

            var summaryPanel = new Panel(summaryTable)
            {
                Header = new PanelHeader("[bold] Change Summary [/]"),
                Border = BoxBorder.Rounded,
                Padding = new Padding(1, 0)
            };
            AnsiConsole.Write(summaryPanel);
            AnsiConsole.WriteLine();

            var detailTable = new Table()
                .Border(TableBorder.SimpleHeavy)
                .BorderStyle(Style.Parse("grey"))
                .AddColumn(new TableColumn("[bold]Change[/]").Width(10))
                .AddColumn(new TableColumn("[bold]Type[/]").Width(22))
                .AddColumn(new TableColumn("[bold]Object[/]"))
                .AddColumn(new TableColumn("[bold]Data Loss[/]").Width(12).Centered());

            foreach (var change in changes.OrderBy(c => c.ChangeType).ThenBy(c => c.ObjectType).ThenBy(c => c.ObjectName))
            {
                var (changeLabel, changeStyle) = change.ChangeType switch
                {
                    ChangeType.Create => ("CREATE", "green"),
                    ChangeType.Alter => ("ALTER", "yellow"),
                    ChangeType.Drop => ("DROP", "red"),
                    _ => ("UNKNOWN", "grey")
                };

                var dataLossLabel = change.CausesDataLoss
                    ? "[red bold]YES[/]"
                    : "[grey]no[/]";

                detailTable.AddRow(
                    $"[{changeStyle} bold]{changeLabel}[/]",
                    $"[{changeStyle}]{Markup.Escape(change.ObjectType)}[/]",
                    $"[white]{Markup.Escape(change.ObjectName)}[/]",
                    dataLossLabel);
            }

            AnsiConsole.Write(detailTable);
            AnsiConsole.WriteLine();
        }

        private static bool ConfirmDeploy(IReadOnlyList<SchemaChange> changes, bool applyWithoutPrompt)
        {
            var hasDataLoss = changes.Any(c => c.CausesDataLoss);
            var hasDrops = changes.Any(c => c.ChangeType == ChangeType.Drop);

            if (applyWithoutPrompt)
            {
                if (hasDataLoss || hasDrops)
                {
                    AnsiConsole.MarkupLine("[yellow]Proceeding with --apply despite potential data loss.[/]");
                }

                return true;
            }

            if (hasDataLoss || hasDrops)
            {
                AnsiConsole.MarkupLine("[red bold]Warning:[/] Some changes [red bold]will cause data loss[/]. This cannot be undone.");
                AnsiConsole.WriteLine();
            }

            if (!IsInteractiveConsole)
            {
                AnsiConsole.MarkupLine("[yellow]Non-interactive terminal detected. Skipping publish prompt. Re-run with --apply to publish.[/]");
                return false;
            }

            return AnsiConsole.Confirm(
                hasDataLoss || hasDrops
                    ? "[yellow]Apply these changes to your local database? (data may be lost)[/]"
                    : "[yellow]Apply these changes to your local database?[/]",
                defaultValue: false);
        }

        private async Task DeployAsync(string dacpacPath, CancellationToken cancellationToken)
        {
            AnsiConsole.WriteLine();

            await RunWithStatusAsync(
                statusMessage: "Publishing schema...",
                statusStyle: "green",
                work: async progress =>
                {
                    await _sqlPackageService.PublishAsync(
                        dacpacPath,
                        _settings.ConnectionStrings.LocalDatabase,
                        progress,
                        cancellationToken);
                });

            AnsiConsole.WriteLine();
            var donePanel = new Panel("[green bold]Database updated successfully.[/]")
            {
                Border = BoxBorder.Rounded,
                Padding = new Padding(2, 1)
            };
            AnsiConsole.Write(donePanel);
        }

        private static string MaskPassword(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return connectionString;
            }

            return System.Text.RegularExpressions.Regex.Replace(
                connectionString,
                @"(?i)(password|pwd)\s*=\s*[^;]*",
                "$1=***");
        }

        private static async Task RunWithStatusAsync(
            string statusMessage,
            string statusStyle,
            Func<IProgress<string>, Task> work)
        {
            if (IsInteractiveConsole)
            {
                await AnsiConsole.Status()
                    .Spinner(Spinner.Known.Dots)
                    .SpinnerStyle(Style.Parse(statusStyle))
                    .StartAsync($"[{statusStyle}]{Markup.Escape(statusMessage)}[/]", async ctx =>
                    {
                        var progress = new Progress<string>(msg =>
                        {
                            ctx.Status($"[{statusStyle}]{Markup.Escape(msg)}[/]");
                        });
                        await work(progress);
                    });

                return;
            }

            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(statusMessage)}[/]");
            await work(new Progress<string>(_ => { }));
        }

        private static bool DetectInteractiveConsole()
        {
            try
            {
                return !Console.IsInputRedirected
                    && !Console.IsOutputRedirected
                    && !Console.IsErrorRedirected
                    && AnsiConsole.Profile.Capabilities.Interactive;
            }
            catch
            {
                return false;
            }
        }
    }
}
