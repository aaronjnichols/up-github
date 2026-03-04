using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UglyToad.PdfPig;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Services;

public sealed class PdfTriageService : IPdfTriageService
{
    public Task<PdfTriageResult> RunAsync(PdfTriageOptions options, CancellationToken cancellationToken = default)
    {
        var source = options.SourceDirectory;
        var digitalOutput = options.DigitalOutputDirectory;
        var scannedOutput = options.ScannedOutputDirectory;

        Directory.CreateDirectory(digitalOutput);
        Directory.CreateDirectory(scannedOutput);

        var pngOutput = string.IsNullOrWhiteSpace(options.PngOutputDirectory)
            ? Path.Combine(scannedOutput, "pngs")
            : options.PngOutputDirectory!;

        var pdfFiles = DiscoverPdfFiles(source);
        var sampleResults = new List<PdfTriageSampleResult>();

        var digitalCount = 0;
        var scannedCount = 0;

        foreach (var pdfPath in pdfFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var (label, avgChars) = Classify(pdfPath, options.Threshold);
            var destinationDirectory = label == "digital" ? digitalOutput : scannedOutput;
            File.Copy(pdfPath, Path.Combine(destinationDirectory, Path.GetFileName(pdfPath)), overwrite: true);

            if (label == "digital")
            {
                digitalCount++;
            }
            else
            {
                scannedCount++;
                if (options.ConvertScanned)
                {
                    ConvertPdfToPngs(pdfPath, pngOutput, options.PngDpi);
                }
            }

            sampleResults.Add(new PdfTriageSampleResult
            {
                FileName = Path.GetFileName(pdfPath),
                Label = label,
                AverageCharactersPerPage = avgChars
            });
        }

        return Task.FromResult(new PdfTriageResult
        {
            DigitalCount = digitalCount,
            ScannedCount = scannedCount,
            Samples = sampleResults
        });
    }

    internal static IReadOnlyList<string> DiscoverPdfFiles(string sourceDirectory)
    {
        if (!Directory.Exists(sourceDirectory))
        {
            return [];
        }

        return Directory
            .EnumerateFiles(sourceDirectory)
            .Where(path => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase))
            .OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    internal static (string Label, double AvgChars) Classify(string pdfPath, int threshold)
    {
        using var document = PdfDocument.Open(pdfPath);
        if (document.NumberOfPages <= 0)
        {
            return ("scanned", 0d);
        }

        var totalCharacters = document.GetPages().Sum(page => page.Text?.Length ?? 0);
        var avgCharacters = totalCharacters / (double)document.NumberOfPages;
        var label = avgCharacters >= threshold ? "digital" : "scanned";
        return (label, avgCharacters);
    }

    internal static void ConvertPdfToPngs(string pdfPath, string outputDirectory, int dpi)
    {
        Directory.CreateDirectory(outputDirectory);

        List<Image<Rgba32>> renderedPages;
        try
        {
            renderedPages = RenderPagesWithDocnet(pdfPath, dpi);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to render PDF '{pdfPath}' to PNG. Conversion aborted to avoid blank fallback images. Ensure Docnet.Core/PDFium runtime is available.",
                ex);
        }

        try
        {
            for (var index = 0; index < renderedPages.Count; index++)
            {
                var page = renderedPages[index];
                var outputPath = Path.Combine(outputDirectory, $"{Path.GetFileNameWithoutExtension(pdfPath)}_page{index + 1:000}.png");
                page.SaveAsPng(outputPath);
            }
        }
        finally
        {
            foreach (var page in renderedPages)
            {
                page.Dispose();
            }
        }
    }

    private static List<Image<Rgba32>> RenderPagesWithDocnet(string pdfPath, int dpi)
    {
        var docLibType = Type.GetType("Docnet.Core.DocLib, Docnet.Core")
            ?? throw new InvalidOperationException("Docnet.Core is required for PDF rendering.");

        var docLibInstance = docLibType.GetProperty("Instance")?.GetValue(null)
            ?? throw new InvalidOperationException("Unable to initialize Docnet DocLib instance.");

        var renderDimensions = CalculateRenderDimensions(pdfPath, dpi);
        var docReader = CreateDocReader(docLibType, docLibInstance, pdfPath, renderDimensions.Width, renderDimensions.Height);
        try
        {
            var pageCount = (int)(docReader.GetType().GetMethod("GetPageCount")?.Invoke(docReader, null)
                ?? throw new InvalidOperationException("Docnet doc reader did not expose page count."));

            var images = new List<Image<Rgba32>>(pageCount);
            for (var pageIndex = 0; pageIndex < pageCount; pageIndex++)
            {
                var pageReader = docReader.GetType().GetMethod("GetPageReader")?.Invoke(docReader, [pageIndex])
                    ?? throw new InvalidOperationException("Docnet doc reader did not expose page reader.");

                try
                {
                    images.Add(RenderPage(pageReader));
                }
                finally
                {
                    (pageReader as IDisposable)?.Dispose();
                }
            }

            return images;
        }
        finally
        {
            (docReader as IDisposable)?.Dispose();
        }
    }

    private static (int Width, int Height) CalculateRenderDimensions(string pdfPath, int dpi)
    {
        using var document = PdfDocument.Open(pdfPath);
        var pages = document.GetPages().ToList();
        if (pages.Count == 0)
        {
            return (1, 1);
        }

        var scale = Math.Max(1, dpi) / 72d;
        var width = pages.Max(page => Math.Max(1, (int)Math.Round(page.Width * scale)));
        var height = pages.Max(page => Math.Max(1, (int)Math.Round(page.Height * scale)));
        return (width, height);
    }

    private static object CreateDocReader(Type docLibType, object instance, string pdfPath, int renderWidth, int renderHeight)
    {
        var methods = docLibType.GetMethods().Where(method => method.Name == "GetDocReader").ToList();
        var pathWithDimensions = methods.FirstOrDefault(method =>
        {
            var parameters = method.GetParameters();
            return parameters.Length == 2 &&
                   parameters[0].ParameterType == typeof(string) &&
                   IsDocnetPageDimensionsType(parameters[1].ParameterType);
        });

        var pathPasswordWithDimensions = methods.FirstOrDefault(method =>
        {
            var parameters = method.GetParameters();
            return parameters.Length == 3 &&
                   parameters[0].ParameterType == typeof(string) &&
                   parameters[1].ParameterType == typeof(string) &&
                   IsDocnetPageDimensionsType(parameters[2].ParameterType);
        });

        var candidate = pathWithDimensions ?? pathPasswordWithDimensions;
        if (candidate is null)
        {
            throw new InvalidOperationException("No compatible Docnet GetDocReader overload for file paths was found.");
        }

        var parameters = candidate.GetParameters();
        var dimensionsParameterIndex = parameters.Length == 2 ? 1 : 2;
        var dimensionsType = parameters[dimensionsParameterIndex].ParameterType;
        var dimensions = Activator.CreateInstance(dimensionsType, [Math.Max(1, renderWidth), Math.Max(1, renderHeight)])
            ?? throw new InvalidOperationException("Unable to instantiate Docnet page dimensions.");

        var invocationArgs = parameters.Length == 2
            ? new object?[] { pdfPath, dimensions }
            : [pdfPath, null, dimensions];

        return candidate.Invoke(instance, invocationArgs)
            ?? throw new InvalidOperationException("Unable to create doc reader for PDF rendering.");
    }

    private static bool IsDocnetPageDimensionsType(Type type)
    {
        var fullName = type.FullName ?? string.Empty;
        return fullName.Equals("Docnet.Core.Models.PageDimensions", StringComparison.Ordinal);
    }

    private static Image<Rgba32> RenderPage(object pageReader)
    {
        var readerType = pageReader.GetType();
        var getPageWidth = readerType.GetMethod("GetPageWidth");
        var getPageHeight = readerType.GetMethod("GetPageHeight");

        var targetWidth = Math.Max(1, Convert.ToInt32(getPageWidth?.Invoke(pageReader, null) ?? 0));
        var targetHeight = Math.Max(1, Convert.ToInt32(getPageHeight?.Invoke(pageReader, null) ?? 0));

        var getImageMethods = readerType.GetMethods().Where(method => method.Name == "GetImage").ToList();
        var sizedMethod = getImageMethods.FirstOrDefault(method =>
        {
            var parameters = method.GetParameters();
            return parameters.Length == 2 && parameters.All(p => p.ParameterType == typeof(int));
        });

        byte[] rawBytes;
        if (sizedMethod is not null)
        {
            rawBytes = (byte[])sizedMethod.Invoke(pageReader, [targetWidth, targetHeight])!;
        }
        else
        {
            var parameterless = getImageMethods.FirstOrDefault(method => method.GetParameters().Length == 0)
                ?? throw new InvalidOperationException("Docnet page reader did not expose GetImage().");

            rawBytes = (byte[])parameterless.Invoke(pageReader, null)!;
            targetWidth = Math.Max(targetWidth, 1);
            targetHeight = Math.Max(targetHeight, 1);
        }

        var expectedLength = targetWidth * targetHeight * 4;
        if (rawBytes.Length != expectedLength)
        {
            var inferredPixels = rawBytes.Length / 4;
            var inferredWidth = targetWidth;
            if (inferredPixels > 0 && targetWidth > 0)
            {
                var inferredHeight = inferredPixels / inferredWidth;
                if (inferredHeight > 0 && inferredHeight * inferredWidth * 4 == rawBytes.Length)
                {
                    targetHeight = inferredHeight;
                }
                else
                {
                    var square = (int)Math.Sqrt(inferredPixels);
                    if (square > 0 && square * square * 4 == rawBytes.Length)
                    {
                        targetWidth = square;
                        targetHeight = square;
                    }
                }
            }
        }

        if (targetWidth <= 0 || targetHeight <= 0 || rawBytes.Length != targetWidth * targetHeight * 4)
        {
            throw new InvalidOperationException("Docnet returned an unexpected page buffer format.");
        }

        using var bgraImage = Image.LoadPixelData<Bgra32>(rawBytes, targetWidth, targetHeight);
        return bgraImage.CloneAs<Rgba32>();
    }
}
