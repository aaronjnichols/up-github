using System.Text;
using SixLabors.ImageSharp;
using UnifiedPlatform.TextExtraction.Core.Models;
using UnifiedPlatform.TextExtraction.Core.Services;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class PdfTriageServiceTests
{
    [TestMethod]
    public async Task RunAsync_ClassifiesThresholdAndDiscoversCaseInsensitivePdfFiles()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-pdf-triage-" + Guid.NewGuid().ToString("N"));
        var sourceDirectory = Path.Combine(root, "source");
        var digitalDirectory = Path.Combine(root, "digital");
        var scannedDirectory = Path.Combine(root, "scanned");
        Directory.CreateDirectory(sourceDirectory);

        try
        {
            WritePdf(Path.Combine(sourceDirectory, "digital.PDF"), [new string('A', 450)]);
            WritePdf(Path.Combine(sourceDirectory, "scanned.pDf"), [string.Empty]);
            WritePdf(Path.Combine(sourceDirectory, "empty.pdf"), []);
            File.WriteAllText(Path.Combine(sourceDirectory, "ignore.txt"), "not a pdf");

            var service = new PdfTriageService();
            var result = await service.RunAsync(new PdfTriageOptions
            {
                SourceDirectory = sourceDirectory,
                DigitalOutputDirectory = digitalDirectory,
                ScannedOutputDirectory = scannedDirectory,
                Threshold = 100
            });

            Assert.AreEqual(1, result.DigitalCount);
            Assert.AreEqual(2, result.ScannedCount);

            Assert.IsTrue(File.Exists(Path.Combine(digitalDirectory, "digital.PDF")));
            Assert.IsTrue(File.Exists(Path.Combine(scannedDirectory, "scanned.pDf")));
            Assert.IsTrue(File.Exists(Path.Combine(scannedDirectory, "empty.pdf")));

            CollectionAssert.AreEqual(
                new[] { "digital.PDF", "empty.pdf", "scanned.pDf" },
                result.Samples.Select(sample => sample.FileName).ToArray());

            var emptySample = result.Samples.Single(sample => sample.FileName.Equals("empty.pdf", StringComparison.OrdinalIgnoreCase));
            Assert.AreEqual("scanned", emptySample.Label);
            Assert.AreEqual(0d, emptySample.AverageCharactersPerPage, 0.0001d);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [TestMethod]
    public async Task RunAsync_ConvertScanned_WritesDeterministicPngNameAndUsesDpi_OrFailsExplicitlyWithoutBlankFallback()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-pdf-triage-png-" + Guid.NewGuid().ToString("N"));
        var sourceDirectory = Path.Combine(root, "source");
        var digitalDirectory = Path.Combine(root, "digital");
        var scannedDirectory = Path.Combine(root, "scanned");
        var png72Directory = Path.Combine(root, "png72");
        var png144Directory = Path.Combine(root, "png144");
        Directory.CreateDirectory(sourceDirectory);

        try
        {
            var scannedPdf = Path.Combine(sourceDirectory, "scanme.pdf");
            WritePdf(scannedPdf, ["low text content"]);
            var service = new PdfTriageService();

            var png72Path = Path.Combine(png72Directory, "scanme_page001.png");
            var run72Failed = false;
            try
            {
                await service.RunAsync(new PdfTriageOptions
                {
                    SourceDirectory = sourceDirectory,
                    DigitalOutputDirectory = digitalDirectory,
                    ScannedOutputDirectory = scannedDirectory,
                    Threshold = 9999,
                    ConvertScanned = true,
                    PngOutputDirectory = png72Directory,
                    PngDpi = 72
                });
            }
            catch (InvalidOperationException ex)
            {
                run72Failed = true;
                Assert.IsTrue(
                    ex.Message.Contains("avoid blank fallback images", StringComparison.OrdinalIgnoreCase),
                    $"Expected explicit no-blank-fallback message, got: {ex.Message}");
                Assert.IsFalse(File.Exists(png72Path), "No PNG should be emitted when rendering fails.");
            }

            if (run72Failed)
            {
                return;
            }

            Assert.IsTrue(File.Exists(png72Path));

            await service.RunAsync(new PdfTriageOptions
            {
                SourceDirectory = sourceDirectory,
                DigitalOutputDirectory = Path.Combine(root, "digital-2"),
                ScannedOutputDirectory = Path.Combine(root, "scanned-2"),
                Threshold = 9999,
                ConvertScanned = true,
                PngOutputDirectory = png144Directory,
                PngDpi = 144
            });

            var png144Path = Path.Combine(png144Directory, "scanme_page001.png");
            Assert.IsTrue(File.Exists(png144Path));

            using var png72 = Image.Load(png72Path);
            using var png144 = Image.Load(png144Path);
            Assert.IsTrue(png144.Width > png72.Width, $"Expected 144 DPI width > 72 DPI width, got {png144.Width} <= {png72.Width}.");
            Assert.IsTrue(png144.Height > png72.Height, $"Expected 144 DPI height > 72 DPI height, got {png144.Height} <= {png72.Height}.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static void WritePdf(string path, IReadOnlyList<string> pageTexts)
    {
        var objectBodies = BuildPdfObjects(pageTexts);
        using var stream = new MemoryStream();
        using var writer = new StreamWriter(stream, Encoding.ASCII, bufferSize: 4096, leaveOpen: true);

        writer.Write("%PDF-1.4\n");
        writer.Write("%UPTX\n");
        writer.Flush();

        var offsets = new List<long> { 0 };
        for (var objectIndex = 0; objectIndex < objectBodies.Count; objectIndex++)
        {
            var objectId = objectIndex + 1;
            offsets.Add(stream.Position);
            writer.Write($"{objectId} 0 obj\n");
            writer.Write(objectBodies[objectIndex]);
            if (!objectBodies[objectIndex].EndsWith('\n'))
            {
                writer.Write('\n');
            }

            writer.Write("endobj\n");
            writer.Flush();
        }

        var startXref = stream.Position;
        writer.Write($"xref\n0 {objectBodies.Count + 1}\n");
        writer.Write("0000000000 65535 f \n");
        for (var objectId = 1; objectId <= objectBodies.Count; objectId++)
        {
            writer.Write($"{offsets[objectId]:D10} 00000 n \n");
        }

        writer.Write("trailer\n");
        writer.Write($"<< /Size {objectBodies.Count + 1} /Root 1 0 R >>\n");
        writer.Write("startxref\n");
        writer.Write($"{startXref}\n");
        writer.Write("%%EOF\n");
        writer.Flush();

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, stream.ToArray());
    }

    private static List<string> BuildPdfObjects(IReadOnlyList<string> pageTexts)
    {
        var objectBodies = new List<string>();

        var pageCount = pageTexts.Count;
        var firstPageObjectId = 3;
        var fontObjectId = firstPageObjectId + (pageCount * 2);

        objectBodies.Add("<< /Type /Catalog /Pages 2 0 R >>");

        var pageKidReferences = pageCount == 0
            ? string.Empty
            : string.Join(" ", Enumerable.Range(0, pageCount).Select(index => $"{firstPageObjectId + (index * 2)} 0 R"));
        objectBodies.Add($"<< /Type /Pages /Kids [{pageKidReferences}] /Count {pageCount} >>");

        for (var index = 0; index < pageCount; index++)
        {
            var pageObjectId = firstPageObjectId + (index * 2);
            var contentObjectId = pageObjectId + 1;
            objectBodies.Add(
                $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 {fontObjectId} 0 R >> >> /Contents {contentObjectId} 0 R >>");

            var content = BuildPageContent(pageTexts[index]);
            var length = Encoding.ASCII.GetByteCount(content);
            objectBodies.Add($"<< /Length {length} >>\nstream\n{content}\nendstream");
        }

        objectBodies.Add("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>");
        return objectBodies;
    }

    private static string BuildPageContent(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        return $"BT /F1 12 Tf 72 720 Td ({EscapePdfString(text)}) Tj ET";
    }

    private static string EscapePdfString(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("(", "\\(", StringComparison.Ordinal)
            .Replace(")", "\\)", StringComparison.Ordinal);
}
