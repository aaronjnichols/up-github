using Docnet.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UglyToad.PdfPig;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.TextExtraction.Core.Services;

public class ConversionResult
{
    public List<byte[]> Pngs { get; set; } = new List<byte[]>();
    public PdfType PdfType { get; set; }
    public double AverageCharacters { get; set; }
}

public enum PdfType
{
    Digital,
    Scanned
}

public sealed class PdfTriageService : IPdfTriageService
{
    public Result<ConversionResult> ConvertPdfToPngs(byte[] bytes, int threshold = 100, int dpi = 150)
    {
        try
        {
            var (label, avgChars) = Classify(bytes, threshold);
            var pngs = ConvertPdfToPngs(bytes, dpi);

            return new ConversionResult
            {
                Pngs = pngs,
                PdfType = label,
                AverageCharacters = avgChars
            };
        }
        catch (Exception ex)
        {
            return Result.Failure<ConversionResult>(Error.Internal(ex.Message));
        }
    }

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
            var destinationDirectory = label == PdfType.Digital ? digitalOutput : scannedOutput;
            File.Copy(pdfPath, Path.Combine(destinationDirectory, Path.GetFileName(pdfPath)), overwrite: true);

            if (label == PdfType.Digital)
            {
                digitalCount++;
            }
            else
            {
                scannedCount++;
                if (options.ConvertScanned)
                {
                    var pdfBytes = File.ReadAllBytes(pdfPath);
                    var pngBytes = ConvertPdfToPngs(pdfBytes, options.PngDpi);

                    for (int i = 0; i < pngBytes.Count; i++)
                    {
                        var outputPath = Path.Combine(pngOutput, $"{Path.GetFileNameWithoutExtension(pdfPath)}_page{i + i:000}.png");
                        File.WriteAllBytes(outputPath, pngBytes[i]);
                    }
                }
            }

            sampleResults.Add(new PdfTriageSampleResult
            {
                FileName = Path.GetFileName(pdfPath),
                Label = label.ToString(),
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

    internal static (PdfType Label, double AvgChars) Classify(string pdfPath, int threshold)
    {
        byte[] pdfBytes = File.ReadAllBytes(pdfPath);

        return Classify(pdfBytes, threshold);
    }

    internal static (PdfType Label, double AvgChars) Classify(byte[] pdfBytes, int threshold)
    {
        using var document = PdfDocument.Open(pdfBytes);
        if (document.NumberOfPages <= 0)
        {
            return (PdfType.Scanned, 0d);
        }

        var totalCharacters = document.GetPages().Sum(page => page.Text?.Length ?? 0);
        var avgCharacters = totalCharacters / (double)document.NumberOfPages;
        var label = avgCharacters >= threshold ? PdfType.Digital : PdfType.Scanned;

        return (label, avgCharacters);
    }

    internal static List<byte[]> ConvertPdfToPngs(byte[] pdfBytes, int dpi)
    {
        var results = new List<byte[]>();

        List<Image<Rgba32>> renderedPages;
        try
        {
            renderedPages = RenderPagesWithDocnet(pdfBytes, dpi);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(
                $"Failed to render PDF to PNG. Conversion aborted to avoid blank fallback images. Ensure Docnet.Core/PDFium runtime is available.",
                ex);
        }

        try
        {
            for (var index = 0; index < renderedPages.Count; index++)
            {
                var page = renderedPages[index];
                using var ms = new MemoryStream();
                page.SaveAsPng(ms);
                results.Add(ms.ToArray());
            }
        }
        finally
        {
            foreach (var page in renderedPages)
            {
                page.Dispose();
            }
        }

        return results;
    }

    private static List<Image<Rgba32>> RenderPagesWithDocnet(byte[] pdfBytes, int dpi)
    {
        var renderDimensions = CalculateRenderDimensions(pdfBytes, dpi);
        var docLib = Docnet.Core.DocLib.Instance;
        var docReader = docLib.GetDocReader(pdfBytes, new PageDimensions(renderDimensions.Width, renderDimensions.Height));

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

    private static (int Width, int Height) CalculateRenderDimensions(byte[] pdfBytes, int dpi)
    {
        using var document = PdfDocument.Open(pdfBytes);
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
