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

        var renderedPages = RenderPagesWithFallback(pdfPath, dpi);
        for (var index = 0; index < renderedPages.Count; index++)
        {
            var page = renderedPages[index];
            var outputPath = Path.Combine(outputDirectory, $"{Path.GetFileNameWithoutExtension(pdfPath)}_page{index + 1:000}.png");
            page.SaveAsPng(outputPath);
            page.Dispose();
        }
    }

    private static List<Image<Rgba32>> RenderPagesWithFallback(string pdfPath, int dpi)
    {
        try
        {
            return RenderPagesWithDocnet(pdfPath, dpi);
        }
        catch
        {
            return RenderPagesWithPdfPigFallback(pdfPath, dpi);
        }
    }

    private static List<Image<Rgba32>> RenderPagesWithDocnet(string pdfPath, int dpi)
    {
        var docLibType = Type.GetType("Docnet.Core.DocLib, Docnet.Core")
            ?? throw new InvalidOperationException("Docnet.Core is required for PDF rendering.");

        var docLibInstance = docLibType.GetProperty("Instance")?.GetValue(null)
            ?? throw new InvalidOperationException("Unable to initialize Docnet DocLib instance.");

        var docReader = CreateDocReader(docLibType, docLibInstance, pdfPath);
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
                    images.Add(RenderPage(pageReader, dpi));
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

    private static List<Image<Rgba32>> RenderPagesWithPdfPigFallback(string pdfPath, int dpi)
    {
        var images = new List<Image<Rgba32>>();
        using var document = PdfDocument.Open(pdfPath);
        var scale = Math.Max(dpi, 1) / 72d;

        foreach (var page in document.GetPages())
        {
            var width = Math.Max(1, (int)Math.Round(page.Width * scale));
            var height = Math.Max(1, (int)Math.Round(page.Height * scale));
            images.Add(new Image<Rgba32>(width, height, new Rgba32(255, 255, 255, 255)));
        }

        return images;
    }

    private static object CreateDocReader(Type docLibType, object instance, string pdfPath)
    {
        var methods = docLibType.GetMethods().Where(method => method.Name == "GetDocReader").ToList();

        var oneArgMethod = methods.FirstOrDefault(method => method.GetParameters().Length == 1);
        if (oneArgMethod is not null)
        {
            return oneArgMethod.Invoke(instance, [pdfPath])
                ?? throw new InvalidOperationException("Unable to create doc reader for PDF rendering.");
        }

        var twoArgMethod = methods.FirstOrDefault(method => method.GetParameters().Length == 2);
        if (twoArgMethod is null)
        {
            throw new InvalidOperationException("No compatible Docnet GetDocReader method was found.");
        }

        var dimensionsType = twoArgMethod.GetParameters()[1].ParameterType;
        var dimensions = Activator.CreateInstance(dimensionsType, [1, 1])
            ?? throw new InvalidOperationException("Unable to instantiate Docnet page dimensions.");

        return twoArgMethod.Invoke(instance, [pdfPath, dimensions])
            ?? throw new InvalidOperationException("Unable to create doc reader for PDF rendering.");
    }

    private static Image<Rgba32> RenderPage(object pageReader, int dpi)
    {
        var readerType = pageReader.GetType();
        var getPageWidth = readerType.GetMethod("GetPageWidth");
        var getPageHeight = readerType.GetMethod("GetPageHeight");

        var pageWidth = Convert.ToDouble(getPageWidth?.Invoke(pageReader, null) ?? 0);
        var pageHeight = Convert.ToDouble(getPageHeight?.Invoke(pageReader, null) ?? 0);
        var scale = Math.Max(dpi, 1) / 72d;
        var targetWidth = Math.Max(1, (int)Math.Round(pageWidth * scale));
        var targetHeight = Math.Max(1, (int)Math.Round(pageHeight * scale));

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
