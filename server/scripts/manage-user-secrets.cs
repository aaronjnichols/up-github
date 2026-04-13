#!/usr/bin/dotnet run

#:property ManagePackageVersionsCentrally=false
#:package Spectre.Console@0.54.0

using System.Diagnostics;
using System.Text.Json;
using Spectre.Console;

return await RunAsync(args);

async Task<int> RunAsync(string[] scriptArgs)
{
    if (scriptArgs.Any(arg => arg.Equals("--help", StringComparison.OrdinalIgnoreCase) || arg.Equals("-h", StringComparison.OrdinalIgnoreCase)))
    {
        ShowHelp();
        return 0;
    }

    var repoRoot = FindRepoRoot(Environment.CurrentDirectory);
    if (repoRoot is null)
    {
        AnsiConsole.MarkupLine("[red]Could not locate the repository root from the current working directory.[/]");
        return 1;
    }

    var webApiProjectPath = Path.Combine(repoRoot, "server", "UnifiedPlatform.WebApi", "UnifiedPlatform.WebApi.csproj");
    var appSettingsPath = Path.Combine(repoRoot, "server", "UnifiedPlatform.WebApi", "appsettings.Development.json");

    AnsiConsole.Write(new Panel("[bold blue]Unified Platform User Secrets Wizard[/]")
        .Border(BoxBorder.Double)
        .Padding(1, 0));
    AnsiConsole.WriteLine();

    var preflight = await RunPreflightAsync(webApiProjectPath, appSettingsPath);
    if (!preflight.Success)
    {
        foreach (var error in preflight.Errors)
        {
            AnsiConsole.MarkupLine($"[red]x[/] {error.EscapeMarkup()}");
        }

        return 1;
    }

    var configValues = LoadScalarConfigValues(appSettingsPath);
    var candidates = BuildCandidates(configValues);
    Dictionary<string, string> configuredSecrets;

    try
    {
        configuredSecrets = await ListConfiguredSecretsAsync(webApiProjectPath);
    }
    catch (Exception ex)
    {
        AnsiConsole.MarkupLine($"[red]x[/] {ex.Message.EscapeMarkup()}");
        return 1;
    }

    var managedSecrets = candidates
        .Select(candidate => new ManagedSecret(
            candidate.GroupKey,
            candidate.GroupLabel,
            candidate.Key,
            candidate.Label,
            candidate.Description,
            candidate.IsSensitive,
            candidate.SourceDescription,
            configuredSecrets.ContainsKey(candidate.Key)))
        .ToList();

    var secretGroups = managedSecrets
        .GroupBy(secret => secret.GroupKey)
        .Select(group => new SecretGroup(
            group.Key,
            group.First().GroupLabel,
            group.OrderBy(secret => secret.Label, StringComparer.Ordinal).ToList()))
        .OrderBy(group => group.Label, StringComparer.Ordinal)
        .ToList();

    RenderSummaryTable(secretGroups);

    if (secretGroups.Count == 0)
    {
        AnsiConsole.MarkupLine("[green]No managed Web API user secrets were discovered.[/]");
        return 0;
    }

    var selectedGroups = PromptForGroupsToManage(secretGroups);
    if (selectedGroups.Count == 0)
    {
        AnsiConsole.MarkupLine("[yellow]No secret groups were selected.[/]");
        return 0;
    }

    var stagedOperations = PromptForSecretOperations(selectedGroups);
    var operationsToApply = stagedOperations.Where(operation => operation.Action is not SecretAction.Skip).ToList();

    if (operationsToApply.Count > 0)
    {
        try
        {
            await ApplySecretsAsync(webApiProjectPath, operationsToApply);
        }
        catch (Exception ex)
        {
            AnsiConsole.MarkupLine($"[red]x[/] {ex.Message.EscapeMarkup()}");
            return 1;
        }
    }

    RenderCompletionSummary(secretGroups.Count, selectedGroups.Count, stagedOperations);
    return 0;
}

static void ShowHelp()
{
    AnsiConsole.MarkupLine("[bold]Usage:[/] [grey]dotnet run server/scripts/manage-user-secrets.cs[/]");
    AnsiConsole.MarkupLine("[bold]Purpose:[/] Configure missing Web API development user secrets using the existing project secret store.");
}

static string? FindRepoRoot(string startDirectory)
{
    var current = new DirectoryInfo(startDirectory);

    while (current is not null)
    {
        var candidate = Path.Combine(current.FullName, "server", "UnifiedPlatform.WebApi", "UnifiedPlatform.WebApi.csproj");
        if (File.Exists(candidate))
        {
            return current.FullName;
        }

        current = current.Parent;
    }

    return null;
}

static async Task<PreflightResult> RunPreflightAsync(string webApiProjectPath, string appSettingsPath)
{
    var errors = new List<string>();

    if (!File.Exists(webApiProjectPath))
    {
        errors.Add($"Web API project was not found at {webApiProjectPath}.");
    }

    if (!File.Exists(appSettingsPath))
    {
        errors.Add($"Development settings file was not found at {appSettingsPath}.");
    }

    if (errors.Count == 0)
    {
        try
        {
            using var _ = JsonDocument.Parse(await File.ReadAllTextAsync(appSettingsPath));
        }
        catch (Exception ex)
        {
            errors.Add($"Development settings could not be parsed: {ex.Message}");
        }
    }

    var dotnetResult = await RunProcessAsync("dotnet", arguments =>
    {
        arguments.Add("--version");
    });

    if (dotnetResult.ExitCode != 0)
    {
        var reason = string.IsNullOrWhiteSpace(dotnetResult.Error)
            ? "The dotnet CLI is not available."
            : dotnetResult.Error.Trim();
        errors.Add(reason);
    }

    return new PreflightResult(errors.Count == 0, errors);
}

static Dictionary<string, string> LoadScalarConfigValues(string appSettingsPath)
{
    using var document = JsonDocument.Parse(File.ReadAllText(appSettingsPath));
    var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    FlattenElement(document.RootElement, result, prefix: null);
    return result;
}

static void FlattenElement(JsonElement element, IDictionary<string, string> values, string? prefix)
{
    switch (element.ValueKind)
    {
        case JsonValueKind.Object:
            foreach (var property in element.EnumerateObject())
            {
                var path = string.IsNullOrWhiteSpace(prefix) ? property.Name : $"{prefix}:{property.Name}";
                FlattenElement(property.Value, values, path);
            }
            break;

        case JsonValueKind.Array:
            var index = 0;
            foreach (var item in element.EnumerateArray())
            {
                var path = string.IsNullOrWhiteSpace(prefix) ? index.ToString() : $"{prefix}:{index}";
                FlattenElement(item, values, path);
                index++;
            }
            break;

        case JsonValueKind.String:
            values[prefix!] = element.GetString() ?? string.Empty;
            break;

        case JsonValueKind.Number:
        case JsonValueKind.True:
        case JsonValueKind.False:
            values[prefix!] = element.ToString();
            break;
    }
}

static List<SecretCandidate> BuildCandidates(IReadOnlyDictionary<string, string> configValues)
{
    var candidates = new List<SecretCandidate>();

    foreach (var definition in SecretCatalog.Definitions)
    {
        if (!configValues.TryGetValue(definition.Key, out var sourceValue))
        {
            continue;
        }

        candidates.Add(new SecretCandidate(
            definition.GroupKey,
            definition.GroupLabel,
            definition.Key,
            definition.Label,
            definition.Description,
            definition.IsSensitive,
            DescribeSourceValue(sourceValue)));
    }

    return candidates;
}

static string DescribeSourceValue(string sourceValue)
{
    if (string.IsNullOrWhiteSpace(sourceValue))
    {
        return "blank in appsettings.Development.json";
    }

    if (sourceValue.Contains("your-secret-key", StringComparison.OrdinalIgnoreCase))
    {
        return "placeholder value in appsettings.Development.json";
    }

    if (sourceValue.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
        sourceValue.Contains("localhost", StringComparison.OrdinalIgnoreCase) ||
        sourceValue.Contains("devstoreaccount1", StringComparison.OrdinalIgnoreCase))
    {
        return "development default in appsettings.Development.json";
    }

    return "value present in appsettings.Development.json";
}

static async Task<Dictionary<string, string>> ListConfiguredSecretsAsync(string webApiProjectPath)
{
    var result = await RunProcessAsync("dotnet", arguments =>
    {
        arguments.Add("user-secrets");
        arguments.Add("list");
        arguments.Add("--project");
        arguments.Add(webApiProjectPath);
    });

    if (result.ExitCode != 0)
    {
        var reason = string.IsNullOrWhiteSpace(result.Error)
            ? "Unable to query configured user secrets."
            : result.Error.Trim();
        throw new InvalidOperationException(reason);
    }

    var configuredSecrets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    var lines = result.Output.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    foreach (var line in lines)
    {
        var separatorIndex = line.IndexOf(" = ", StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            continue;
        }

        configuredSecrets[line[..separatorIndex]] = line[(separatorIndex + 3)..];
    }

    return configuredSecrets;
}

static void RenderSummaryTable(IReadOnlyList<SecretGroup> secretGroups)
{
    var managedSecrets = secretGroups.SelectMany(group => group.Secrets).ToList();
    var configuredCount = managedSecrets.Count(secret => secret.IsConfigured);
    var missingCount = managedSecrets.Count - configuredCount;

    var summary = new Table().Border(TableBorder.Rounded);
    summary.AddColumn("Status");
    summary.AddColumn("Count");
    summary.AddRow("Managed groups", secretGroups.Count.ToString());
    summary.AddRow("Managed keys", managedSecrets.Count.ToString());
    summary.AddRow("Already configured", configuredCount.ToString());
    summary.AddRow("Missing", missingCount.ToString());

    AnsiConsole.Write(summary);
    AnsiConsole.WriteLine();

    if (secretGroups.Count == 0)
    {
        return;
    }

    var managedTable = new Table().Border(TableBorder.Rounded);
    managedTable.AddColumn("Group");
    managedTable.AddColumn("Items");
    managedTable.AddColumn("Configured");
    managedTable.AddColumn("Missing");

    foreach (var group in secretGroups)
    {
        var configuredInGroup = group.Secrets.Count(secret => secret.IsConfigured);
        var missingInGroup = group.Secrets.Count - configuredInGroup;

        managedTable.AddRow(
            group.Label,
            group.Secrets.Count.ToString(),
            configuredInGroup.ToString(),
            missingInGroup.ToString());
    }

    AnsiConsole.Write(managedTable);
    AnsiConsole.WriteLine();
}

static List<SecretGroup> PromptForGroupsToManage(IReadOnlyList<SecretGroup> secretGroups)
{
    var prompt = new MultiSelectionPrompt<SecretGroup>()
        .Title("Select the secret groups you want to manage")
        .InstructionsText("[grey](Press [blue]<space>[/] to toggle, [green]<enter>[/] to confirm)[/]")
        .UseConverter(group => BuildGroupSelectionLabel(group))
        .NotRequired();

    foreach (var group in secretGroups)
    {
        prompt.AddChoice(group);
    }

    return AnsiConsole.Prompt(prompt).ToList();
}

static string BuildGroupSelectionLabel(SecretGroup group)
{
    var configuredCount = group.Secrets.Count(secret => secret.IsConfigured);
    var missingCount = group.Secrets.Count - configuredCount;
    return $"{group.Label} ({configuredCount} configured, {missingCount} missing)";
}

static List<SecretOperation> PromptForSecretOperations(IReadOnlyList<SecretGroup> selectedGroups)
{
    var operations = new List<SecretOperation>();

    foreach (var group in selectedGroups)
    {
        AnsiConsole.Write(new Rule($"[yellow]{group.Label.EscapeMarkup()}[/]"));

        foreach (var secret in group.Secrets)
        {
            AnsiConsole.MarkupLine($"[bold]{secret.Label.EscapeMarkup()}[/]");
            AnsiConsole.MarkupLine(secret.Description.EscapeMarkup());
            AnsiConsole.MarkupLine($"[grey]{secret.Key.EscapeMarkup()}[/]");
            AnsiConsole.MarkupLine($"[grey]{secret.SourceDescription.EscapeMarkup()}[/]");

            var actionPrompt = new SelectionPrompt<SecretAction>()
                .Title("Choose an action")
                .UseConverter(action => GetActionLabel(secret, action));

            actionPrompt.AddChoice(secret.IsConfigured ? SecretAction.Edit : SecretAction.Add);
            if (secret.IsConfigured)
            {
                actionPrompt.AddChoice(SecretAction.Remove);
            }

            actionPrompt.AddChoice(SecretAction.Skip);

            var action = AnsiConsole.Prompt(actionPrompt);

            if (action is SecretAction.Skip)
            {
                operations.Add(new SecretOperation(secret.Key, action, null));
                AnsiConsole.WriteLine();
                continue;
            }

            if (action is SecretAction.Remove)
            {
                operations.Add(new SecretOperation(secret.Key, action, null));
                AnsiConsole.WriteLine();
                continue;
            }

            var promptText = $"{(action is SecretAction.Add ? "Enter" : "Update")} {secret.Label.ToLowerInvariant()}";
            TextPrompt<string> valuePrompt = new TextPrompt<string>(promptText)
                .Validate(value => string.IsNullOrWhiteSpace(value)
                    ? ValidationResult.Error("[red]A value is required unless you skip this item.[/]")
                    : ValidationResult.Success());

            if (secret.IsSensitive)
            {
                valuePrompt = valuePrompt.Secret();
            }

            var value = AnsiConsole.Prompt(valuePrompt).Trim();
            operations.Add(new SecretOperation(secret.Key, action, value));
            AnsiConsole.WriteLine();
        }
    }

    return operations;
}

static string GetActionLabel(ManagedSecret secret, SecretAction action) =>
    action switch
    {
        SecretAction.Add => "Add value",
        SecretAction.Edit => secret.IsConfigured ? "Edit value" : "Add value",
        SecretAction.Remove => "Remove secret",
        SecretAction.Skip => "Skip for now",
        _ => action.ToString()
    };

static async Task ApplySecretsAsync(string webApiProjectPath, IReadOnlyList<SecretOperation> operations)
{
    await AnsiConsole.Status()
        .Spinner(Spinner.Known.Dots)
        .StartAsync("Writing user secrets...", async _ =>
        {
            foreach (var operation in operations)
            {
                var result = await RunProcessAsync("dotnet", arguments =>
                {
                    arguments.Add("user-secrets");

                    if (operation.Action is SecretAction.Remove)
                    {
                        arguments.Add("remove");
                        arguments.Add(operation.Key);
                    }
                    else
                    {
                        arguments.Add("set");
                        arguments.Add(operation.Key);
                        arguments.Add(operation.Value!);
                    }

                    arguments.Add("--project");
                    arguments.Add(webApiProjectPath);
                });

                if (result.ExitCode != 0)
                {
                    var reason = string.IsNullOrWhiteSpace(result.Error)
                        ? $"Failed to apply action '{operation.Action}' for '{operation.Key}'."
                        : result.Error.Trim();
                    throw new InvalidOperationException(reason);
                }
            }
        });
}

static void RenderCompletionSummary(int totalManagedGroupCount, int selectedGroupCount, IReadOnlyList<SecretOperation> operations)
{
    var addedCount = operations.Count(operation => operation.Action is SecretAction.Add);
    var editedCount = operations.Count(operation => operation.Action is SecretAction.Edit);
    var removedCount = operations.Count(operation => operation.Action is SecretAction.Remove);
    var skippedCount = operations.Count(operation => operation.Action is SecretAction.Skip);
    var touchedItemCount = addedCount + editedCount + removedCount + skippedCount;

    var completion = new Table().Border(TableBorder.Rounded);
    completion.AddColumn("Result");
    completion.AddColumn("Count");
    completion.AddRow("Managed groups", totalManagedGroupCount.ToString());
    completion.AddRow("Selected groups", selectedGroupCount.ToString());
    completion.AddRow("Touched items", touchedItemCount.ToString());
    completion.AddRow("Added", addedCount.ToString());
    completion.AddRow("Edited", editedCount.ToString());
    completion.AddRow("Removed", removedCount.ToString());
    completion.AddRow("Skipped", skippedCount.ToString());

    AnsiConsole.Write(completion);
    AnsiConsole.MarkupLine("[green]User secrets wizard complete.[/]");
}

static async Task<ProcessResult> RunProcessAsync(string fileName, Action<System.Collections.ObjectModel.Collection<string>> configureArguments)
{
    var startInfo = new ProcessStartInfo
    {
        FileName = fileName,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        UseShellExecute = false,
        CreateNoWindow = true,
    };

    configureArguments(startInfo.ArgumentList);

    using var process = new Process
    {
        StartInfo = startInfo,
    };

    process.Start();

    var outputTask = process.StandardOutput.ReadToEndAsync();
    var errorTask = process.StandardError.ReadToEndAsync();

    await process.WaitForExitAsync();

    return new ProcessResult(
        process.ExitCode,
        await outputTask,
        await errorTask);
}

sealed record SecretDefinition(string GroupKey, string GroupLabel, string Key, string Label, string Description, bool IsSensitive);

sealed record SecretCandidate(
    string GroupKey,
    string GroupLabel,
    string Key,
    string Label,
    string Description,
    bool IsSensitive,
    string SourceDescription);

sealed record ManagedSecret(
    string GroupKey,
    string GroupLabel,
    string Key,
    string Label,
    string Description,
    bool IsSensitive,
    string SourceDescription,
    bool IsConfigured);

sealed record SecretGroup(string Key, string Label, IReadOnlyList<ManagedSecret> Secrets);

sealed record SecretOperation(string Key, SecretAction Action, string? Value);

sealed record PreflightResult(bool Success, IReadOnlyList<string> Errors);

sealed record ProcessResult(int ExitCode, string Output, string Error);

enum SecretAction
{
    Add,
    Edit,
    Remove,
    Skip
}

static class SecretCatalog
{
    public static readonly SecretDefinition[] Definitions =
    [
        new(
            "ApplicationInsights",
            "Application Insights",
            "ApplicationInsights:ConnectionString",
            "Application Insights connection string",
            "Azure Application Insights connection string for local diagnostics.",
            true),
        new(
            "ApplicationInsights",
            "Application Insights",
            "ApplicationInsights:WorkspaceId",
            "Application Insights workspace ID",
            "Log Analytics workspace identifier used by development tooling.",
            false),
        new(
            "ApplicationInsights",
            "Application Insights",
            "ApplicationInsights:ManagedIdentityClientId",
            "Application Insights managed identity client ID",
            "Managed identity client ID used for Application Insights queries.",
            false),
        new(
            "ConnectionStrings",
            "Connection Strings",
            "ConnectionStrings:azureConnectionString",
            "Azure Storage connection string",
            "Azure Storage or Azurite connection string used by the Web API.",
            true),
        new(
            "ConnectionStrings",
            "Connection Strings",
            "ConnectionStrings:biConnectionString",
            "Atwell BI connection string",
            "SQL connection string for the Atwell BI database.",
            true),
        new(
            "ConnectionStrings",
            "Connection Strings",
            "ConnectionStrings:unifiedPlatformConnectionString",
            "Unified Platform connection string",
            "Primary SQL connection string for the Unified Platform database.",
            true),
        new(
            "ConnectionStrings",
            "Connection Strings",
            "ConnectionStrings:visionConnectionString",
            "Vision connection string",
            "SQL connection string for the Vision database.",
            true),
        new(
            "ProjectLocator",
            "Project Locator",
            "ProjectLocator:ApiKey",
            "Project Locator API key",
            "Shared API key used by the Project Locator integration.",
            true),
        new(
            "MicrosoftGraph",
            "Microsoft Graph",
            "MicrosoftGraph:AppId",
            "Microsoft Graph app ID",
            "Application registration ID for Microsoft Graph access.",
            false),
        new(
            "MicrosoftGraph",
            "Microsoft Graph",
            "MicrosoftGraph:ClientSecret",
            "Microsoft Graph client secret",
            "Client secret for the Microsoft Graph application registration.",
            true),
        new(
            "MicrosoftGraph",
            "Microsoft Graph",
            "MicrosoftGraph:TenantId",
            "Microsoft Graph tenant ID",
            "Microsoft Entra tenant ID for the Graph application registration.",
            false),
        new(
            "PDQConnect",
            "PDQ Connect",
            "PDQConnect:ApiKey",
            "PDQ Connect API key",
            "API key used for PDQ Connect requests.",
            true),
    ];
}
