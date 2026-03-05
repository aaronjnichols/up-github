using Microsoft.Extensions.DependencyInjection;
using UnifiedPlatform.TextExtraction.Core;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Models;

var parseResult = CommandLineOptions.TryParse(args, PipelineMode.Native);
if (!parseResult.IsSuccess || parseResult.Value is null)
{
    Console.WriteLine(parseResult.Error);
    Console.WriteLine();
    Console.WriteLine(CommandLineOptions.UsageText);
    return 1;
}

var options = parseResult.Value;

if (options.IsPdfTriage)
{
    return await RunPdfTriageAsync(options);
}

if (options.PipelineMode != PipelineMode.Native)
{
    Console.WriteLine("Only the native pipeline is supported. Remove --pipeline or set --pipeline native.");
    return 1;
}

if (options.SkipPython || !string.IsNullOrWhiteSpace(options.PythonPath))
{
    Console.WriteLine("Native pipeline selected: python-related flags are accepted but ignored.");
}

var runOptions = options.ToRunOptions();
var result = await ExecuteNativePipelineAsync(runOptions);

if (!string.IsNullOrWhiteSpace(result.ParsedOutputPath))
{
    Console.WriteLine($"Wrote parsed output: {result.ParsedOutputPath}");
}

if (!string.IsNullOrWhiteSpace(result.RunsheetCsvPath))
{
    Console.WriteLine($"Wrote runsheet csv: {result.RunsheetCsvPath}");
}

if (!string.IsNullOrWhiteSpace(result.RunsheetXlsxPath))
{
    Console.WriteLine($"Wrote runsheet xlsx: {result.RunsheetXlsxPath}");
}

if (result.OverlayFailures.Count == 0)
{
    if (!string.IsNullOrWhiteSpace(result.OverlaysDirectory))
    {
        Console.WriteLine($"Wrote overlays: {result.OverlaysDirectory}");
    }
}
else
{
    Console.WriteLine("Overlay generation failed for one or more samples.");
    foreach (var failure in result.OverlayFailures)
    {
        Console.WriteLine(failure);
    }
}

if (result.IsFailure)
{
    Console.WriteLine(result.FailureReason ?? "Native pipeline failed.");
    return 1;
}

return 0;

static async Task<int> RunPdfTriageAsync(CommandLineOptions options)
{
    if (options.PdfTriage is null)
    {
        Console.WriteLine("Missing pdf-triage options.");
        return 1;
    }

    var services = new ServiceCollection();
    services.AddTextExtractionCore();

    using var serviceProvider = services.BuildServiceProvider();
    var triageService = serviceProvider.GetRequiredService<IPdfTriageService>();

    PdfTriageResult result;
    try
    {
        result = await triageService.RunAsync(options.PdfTriage);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"pdf-triage failed: {ex.Message}");
        return 1;
    }

    foreach (var sample in result.Samples)
    {
        Console.WriteLine($"{sample.FileName} -> {sample.Label}  (avg {sample.AverageCharactersPerPage:F1} chars/page, threshold={options.PdfTriage.Threshold})");
    }

    Console.WriteLine();
    Console.WriteLine($"Done: {result.DigitalCount} digital, {result.ScannedCount} scanned/handwritten");
    return 0;
}

static async Task<TextExtractionPipelineResult> ExecuteNativePipelineAsync(TextExtractionRunOptions runOptions)
{
    var services = new ServiceCollection();
    services.AddTextExtractionCore();

    using var serviceProvider = services.BuildServiceProvider();
    var pipeline = serviceProvider.GetRequiredService<ITextExtractionPipeline>();
    return await pipeline.RunAsync(runOptions);
}
