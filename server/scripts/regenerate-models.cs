#!/usr/bin/dotnet run

// Reference required NuGet packages
#:package Newtonsoft.Json version 13.0.3
#:package Microsoft.Data.SqlClient version 5.2.0
#:package Spectre.Console version 0.49.1

using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Microsoft.Data.SqlClient;
using Spectre.Console;

// Main execution
return await Run();

async Task<int> Run()
{
    try
    {
        // Display header
        AnsiConsole.Write(
            new Panel("[bold blue]EF Core Power Tools Model Regeneration[/]")
                .Border(BoxBorder.Double)
                .Padding(1, 0));
        AnsiConsole.WriteLine();

        // Determine paths
        var scriptPath = GetScriptDirectory();
        var serverPath = Path.GetDirectoryName(scriptPath)!;
        var modelsPath = Path.Combine(serverPath, "UnifiedPlatform.Models");
        var cliConfigPath = Path.Combine(modelsPath, "efpt-cli.config.json");
        var vsConfigPath = Path.Combine(modelsPath, "efpt.config.json");

        // Get connection string
        var connectionString = await GetConnectionString(serverPath);
        if (string.IsNullOrEmpty(connectionString))
        {
            return 1;
        }

        // Check prerequisites
        if (!CheckPrerequisites())
        {
            return 1;
        }

        // Connect to database and discover schemas
        AnsiConsole.Status()
            .Start("Connecting to database...", ctx =>
            {
                ctx.Spinner(Spinner.Known.Dots);
                ctx.Status("Discovering database schemas...");
            });

        var schemas = await DiscoverDatabaseSchemas(connectionString);
        if (schemas == null || schemas.Count == 0)
        {
            AnsiConsole.MarkupLine("[red]✗ No schemas discovered[/]");
            return 1;
        }

        AnsiConsole.MarkupLine($"[green]✓[/] Connected to database");
        AnsiConsole.MarkupLine($"[green]✓[/] Discovered {schemas.Count} schema(s):");
        foreach (var schema in schemas)
        {
            AnsiConsole.MarkupLine($"  [grey]-[/] {schema}");
        }
        AnsiConsole.WriteLine();

        // Update configuration with new schemas
        var newSchemas = await UpdateSchemaConfiguration(cliConfigPath, vsConfigPath, schemas);
        if (newSchemas.Count > 0)
        {
            AnsiConsole.MarkupLine($"[green]✓[/] Added {newSchemas.Count} new schema configuration(s):");
            foreach (var schema in newSchemas)
            {
                AnsiConsole.MarkupLine($"  [green]+[/] {schema}");
            }
        }
        else
        {
            AnsiConsole.MarkupLine("[green]✓[/] No new schemas to configure");
        }
        AnsiConsole.WriteLine();

        // Run EF Core Power Tools CLI
        AnsiConsole.Status()
            .Start("Running EF Core Power Tools CLI...", ctx =>
            {
                ctx.Spinner(Spinner.Known.Dots);
            });

        var exitCode = await RunEfptCli(cliConfigPath);
        if (exitCode != 0)
        {
            AnsiConsole.MarkupLine("[red]✗ EF Core Power Tools CLI failed[/]");
            return 1;
        }

        AnsiConsole.MarkupLine("[green]✓[/] EF Core Power Tools CLI completed successfully");
        AnsiConsole.WriteLine();

        // Detect changed files
        var changedFiles = await DetectChangedFiles(modelsPath);
        if (changedFiles.Count > 0)
        {
            AnsiConsole.MarkupLine($"[green]✓[/] Files changed ([yellow]{changedFiles.Count}[/]):");
            var table = new Table();
            table.AddColumn("Status");
            table.AddColumn("File");
            table.Border(TableBorder.Rounded);

            foreach (var file in changedFiles)
            {
                var status = file.StartsWith("M") ? "[yellow]Modified[/]" :
                            file.StartsWith("A") ? "[green]Added[/]" :
                            file.StartsWith("D") ? "[red]Deleted[/]" : "[grey]Unknown[/]";
                var fileName = file.Length > 2 ? file.Substring(3) : file;
                table.AddRow(status, fileName);
            }

            AnsiConsole.Write(table);
        }
        else
        {
            AnsiConsole.MarkupLine("[yellow]⚠[/] No file changes detected");
        }
        AnsiConsole.WriteLine();

        // Display next steps
        DisplayNextSteps();

        return 0;
    }
    catch (Exception ex)
    {
        AnsiConsole.WriteLine();
        AnsiConsole.WriteException(ex);
        return 1;
    }
}

string GetScriptDirectory()
{
    // Get the directory where this script is located
    var scriptPath = Environment.CurrentDirectory;

    // Check if we're in the scripts directory
    if (Path.GetFileName(scriptPath) == "scripts")
    {
        return scriptPath;
    }

    // Check if scripts directory exists in current directory
    var scriptsDir = Path.Combine(scriptPath, "scripts");
    if (Directory.Exists(scriptsDir))
    {
        return scriptsDir;
    }

    // Assume we're in the server root
    return scriptPath;
}

async Task<string?> GetConnectionString(string serverPath)
{
    // Option 1: Command line argument
    if (args.Length > 0 && !string.IsNullOrEmpty(args[0]))
    {
        AnsiConsole.MarkupLine("[green]✓[/] Using connection string from command line");
        return args[0];
    }

    // Option 2: Environment variable
    var envConnectionString = Environment.GetEnvironmentVariable("UNIFIED_PLATFORM_CONNECTION_STRING");
    if (!string.IsNullOrEmpty(envConnectionString))
    {
        AnsiConsole.MarkupLine("[green]✓[/] Using connection string from environment variable");
        return envConnectionString;
    }

    // Option 3: appsettings.Development.json
    var settingsPath = Path.Combine(serverPath, "UnifiedPlatform.WebApi", "appsettings.Development.json");
    if (File.Exists(settingsPath))
    {
        try
        {
            var settings = JObject.Parse(await File.ReadAllTextAsync(settingsPath));
            var connectionString = settings["ConnectionStrings"]?["unifiedPlatformConnectionString"]?.ToString();
            if (!string.IsNullOrEmpty(connectionString))
            {
                AnsiConsole.MarkupLine("[green]✓[/] Using connection string from appsettings.Development.json");
                return connectionString;
            }
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[yellow]⚠[/] Failed to read appsettings.Development.json: {ex.Message}");
        }
    }

    // No connection string found
    AnsiConsole.MarkupLine("[red]✗ Connection string not found[/]");
    AnsiConsole.MarkupLine("[yellow]Provide connection string via:[/]");
    AnsiConsole.MarkupLine("  1. Command line: [grey]dotnet run scripts/regenerate-models.cs -- \"your-connection-string\"[/]");
    AnsiConsole.MarkupLine("  2. Environment variable: [grey]UNIFIED_PLATFORM_CONNECTION_STRING[/]");
    AnsiConsole.MarkupLine("  3. appsettings.Development.json: [grey]ConnectionStrings.unifiedPlatformConnectionString[/]");
    return null;
}

bool CheckPrerequisites()
{
    // Check if EFPT CLI is installed
    try
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "efpt",
                Arguments = "--version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        process.WaitForExit();

        if (process.ExitCode != 0)
        {
            throw new Exception("EFPT returned non-zero exit code");
        }
    }
    catch
    {
        AnsiConsole.MarkupLine("[red]✗ EF Core Power Tools CLI not found[/]");
        AnsiConsole.MarkupLine("[yellow]Install it with:[/] [grey]dotnet tool install -g ErikEJ.EFCorePowerTools.Cli[/]");
        return false;
    }

    return true;
}

async Task<List<string>?> DiscoverDatabaseSchemas(string connectionString)
{
    try
    {
        var schemas = new List<string>();

        using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();

        var query = @"
            SELECT DISTINCT s.name
            FROM sys.schemas s
            INNER JOIN sys.tables t ON s.schema_id = t.schema_id
            WHERE s.name NOT IN ('sys', 'INFORMATION_SCHEMA', 'guest', 'db_owner', 'db_accessadmin',
                                'db_securityadmin', 'db_ddladmin', 'db_backupoperator', 'db_datareader',
                                'db_datawriter', 'db_denydatareader', 'db_denydatawriter')
            ORDER BY s.name";

        using var command = new SqlCommand(query, connection);
        using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            schemas.Add(reader.GetString(0));
        }

        return schemas;
    }
    catch (SqlException ex)
    {
        AnsiConsole.MarkupLine($"[red]✗ Database connection failed: {ex.Message}[/]");
        AnsiConsole.MarkupLine("[yellow]Make sure the database is running and connection string is correct.[/]");
        return null;
    }
}

async Task<List<string>> UpdateSchemaConfiguration(string cliConfigPath, string vsConfigPath, List<string> discoveredSchemas)
{
    var newSchemas = new List<string>();

    try
    {
        // Read CLI config
        var cliConfig = JObject.Parse(await File.ReadAllTextAsync(cliConfigPath));
        var renamings = cliConfig["Renamings"] as JArray;

        if (renamings == null)
        {
            renamings = new JArray();
            cliConfig["Renamings"] = renamings;
        }

        // Check which schemas need to be added
        foreach (var schema in discoveredSchemas)
        {
            var existingConfig = renamings.FirstOrDefault(r => r["SchemaName"]?.ToString() == schema);
            if (existingConfig == null)
            {
                // Add new schema configuration
                var newSchemaConfig = new JObject
                {
                    ["SchemaName"] = schema,
                    ["UseSchemaName"] = true
                };
                renamings.Add(newSchemaConfig);
                newSchemas.Add(schema);
            }
        }

        // Write updated CLI config
        if (newSchemas.Count > 0)
        {
            await File.WriteAllTextAsync(cliConfigPath, cliConfig.ToString(Formatting.Indented));

            // Also update VS config if it exists
            if (File.Exists(vsConfigPath))
            {
                var vsConfig = JObject.Parse(await File.ReadAllTextAsync(vsConfigPath));
                vsConfig["Renamings"] = renamings;
                await File.WriteAllTextAsync(vsConfigPath, vsConfig.ToString(Formatting.Indented));
            }
        }

        return newSchemas;
    }
    catch (JsonException ex)
    {
        AnsiConsole.MarkupLine($"[red]✗ Failed to parse configuration file: {ex.Message}[/]");
        AnsiConsole.MarkupLine($"[yellow]Check {cliConfigPath} for JSON syntax errors[/]");
        throw;
    }
}

async Task<int> RunEfptCli(string configPath)
{
    try
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "efpt",
                Arguments = $"\"{configPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = Path.GetDirectoryName(configPath)
            }
        };

        process.OutputDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                AnsiConsole.MarkupLine($"[grey]{e.Data.EscapeMarkup()}[/]");
            }
        };

        process.ErrorDataReceived += (sender, e) =>
        {
            if (!string.IsNullOrEmpty(e.Data))
            {
                AnsiConsole.MarkupLine($"[red]{e.Data.EscapeMarkup()}[/]");
            }
        };

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync();

        return process.ExitCode;
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine($"[red]✗ Failed to run EFPT CLI: {ex.Message}[/]");
        return 1;
    }
}

async Task<List<string>> DetectChangedFiles(string modelsPath)
{
    var changedFiles = new List<string>();

    try
    {
        var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = $"status --porcelain \"{modelsPath}\"",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.Start();
        var output = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();

        if (process.ExitCode == 0 && !string.IsNullOrEmpty(output))
        {
            changedFiles = output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                                 .Select(line => line.Trim())
                                 .Where(line => !string.IsNullOrEmpty(line))
                                 .ToList();
        }
    }
    catch
    {
        // Git not available or failed - not critical
        AnsiConsole.MarkupLine("[yellow]⚠[/] Git not available. Cannot detect changed files.");
    }

    return changedFiles;
}

void DisplayNextSteps()
{
    var panel = new Panel(
        new Markup(
            "[bold]Next Steps:[/]\n\n" +
            "1. Review the generated files\n" +
            "2. Build the project: [grey]dotnet build UnifiedPlatform.sln[/]\n" +
            "3. Run tests: [grey]dotnet test UnifiedPlatform.sln[/]\n" +
            "4. Commit changes: [grey]git add . && git commit -m \"Regenerate EF models\"[/]"
        ))
        .Header("[bold yellow]Success![/]")
        .Border(BoxBorder.Rounded)
        .BorderColor(Color.Green);

    AnsiConsole.Write(panel);
}
