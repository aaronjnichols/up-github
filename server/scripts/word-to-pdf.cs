#!/usr/bin/dotnet run

#:property ManagePackageVersionsCentrally=false
#:package Spectre.Console@0.54.0

using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Spectre.Console;

return Run();

int Run()
{
    AnsiConsole.Write(
        new Panel("[bold blue]Word to PDF Converter[/]")
            .Border(BoxBorder.Double)
            .Padding(1, 0));
    AnsiConsole.WriteLine();

    if (args.Length == 0 || string.IsNullOrWhiteSpace(args[0]))
    {
        AnsiConsole.MarkupLine("[red]✗ No input file specified[/]");
        AnsiConsole.MarkupLine("[yellow]Usage:[/] [grey]dotnet run word-to-pdf.cs -- <path-to-word-document>[/]");
        return 1;
    }

    var inputPath = Path.GetFullPath(args[0]);

    if (!File.Exists(inputPath))
    {
        AnsiConsole.MarkupLine($"[red]✗ File not found:[/] {inputPath.EscapeMarkup()}");
        return 1;
    }

    var ext = Path.GetExtension(inputPath).ToLowerInvariant();
    if (ext != ".docx" && ext != ".doc")
    {
        AnsiConsole.MarkupLine($"[red]✗ Unsupported file type:[/] [yellow]{ext.EscapeMarkup()}[/] (expected .docx or .doc)");
        return 1;
    }

    AnsiConsole.MarkupLine($"[green]✓[/] Input: {inputPath.EscapeMarkup()}");

    var soffice = FindLibreOffice();
    if (soffice == null)
    {
        AnsiConsole.MarkupLine("[red]✗ LibreOffice not found[/]");
        AnsiConsole.MarkupLine("[yellow]Install LibreOffice from:[/] [grey]https://www.libreoffice.org/download/libreoffice/[/]");
        AnsiConsole.MarkupLine("[yellow]Or set the SOFFICE_PATH environment variable to the soffice executable.[/]");
        return 1;
    }

    AnsiConsole.MarkupLine($"[green]✓[/] LibreOffice: {soffice.EscapeMarkup()}");

    var outputDir = Path.GetDirectoryName(inputPath)!;
    var expectedOutput = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(inputPath) + ".pdf");

    AnsiConsole.WriteLine();

    var exitCode = 0;
    AnsiConsole.Status()
        .Start("Converting...", ctx =>
        {
            ctx.Spinner(Spinner.Known.Dots);
            exitCode = RunConversion(soffice, inputPath, outputDir);
        });

    if (exitCode != 0)
    {
        AnsiConsole.MarkupLine("[red]✗ Conversion failed[/]");
        return 1;
    }

    if (!File.Exists(expectedOutput))
    {
        AnsiConsole.MarkupLine($"[red]✗ Conversion finished but output file not found:[/] {expectedOutput.EscapeMarkup()}");
        return 1;
    }

    var fileInfo = new FileInfo(expectedOutput);
    AnsiConsole.MarkupLine($"[green]✓[/] Output: {expectedOutput.EscapeMarkup()}");
    AnsiConsole.MarkupLine($"[green]✓[/] Size:   {fileInfo.Length / 1024.0:F1} KB");
    AnsiConsole.WriteLine();

    return 0;
}

string? FindLibreOffice()
{
    var envPath = Environment.GetEnvironmentVariable("SOFFICE_PATH");
    if (!string.IsNullOrEmpty(envPath) && File.Exists(envPath))
        return envPath;

    if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
    {
        string[] candidates =
        [
            @"C:\Program Files\LibreOffice\program\soffice.exe",
            @"C:\Program Files (x86)\LibreOffice\program\soffice.exe",
        ];
        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
                return candidate;
        }
    }
    else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
    {
        string[] candidates =
        [
            "/Applications/LibreOffice.app/Contents/MacOS/soffice",
        ];
        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
                return candidate;
        }
    }
    else
    {
        string[] candidates =
        [
            "/usr/bin/soffice",
            "/usr/lib/libreoffice/program/soffice",
            "/opt/libreoffice/program/soffice",
        ];
        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
                return candidate;
        }
    }

    return null;
}

int RunConversion(string soffice, string inputPath, string outputDir)
{
    var process = new Process
    {
        StartInfo = new ProcessStartInfo
        {
            FileName = soffice,
            Arguments = $"--headless --convert-to pdf --outdir \"{outputDir}\" \"{inputPath}\"",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        },
    };

    process.OutputDataReceived += (_, e) =>
    {
        if (!string.IsNullOrEmpty(e.Data))
            AnsiConsole.MarkupLine($"[grey]{e.Data.EscapeMarkup()}[/]");
    };

    process.ErrorDataReceived += (_, e) =>
    {
        if (!string.IsNullOrEmpty(e.Data))
            AnsiConsole.MarkupLine($"[red]{e.Data.EscapeMarkup()}[/]");
    };

    process.Start();
    process.BeginOutputReadLine();
    process.BeginErrorReadLine();
    process.WaitForExit();

    return process.ExitCode;
}
