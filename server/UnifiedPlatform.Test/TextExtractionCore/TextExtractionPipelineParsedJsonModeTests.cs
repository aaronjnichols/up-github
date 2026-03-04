using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UnifiedPlatform.TextExtraction.Core;
using UnifiedPlatform.TextExtraction.Core.Abstractions;
using UnifiedPlatform.TextExtraction.Core.Models;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class TextExtractionPipelineParsedJsonModeTests
{
    [TestMethod]
    public async Task RunAsync_ParsedJsonMode_WritesParityArtifacts()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-native-pipeline-parsed-" + Guid.NewGuid().ToString("N"));
        var inputDirectory = Path.Combine(root, "input");
        var outputDirectory = Path.Combine(root, "output");
        Directory.CreateDirectory(inputDirectory);

        var imagePath = Path.Combine(inputDirectory, "123_page001.png");
        var parsedJsonPath = Path.Combine(root, "seed_parsed_output.json");

        try
        {
            using (var image = new Image<Rgba32>(120, 80, new Rgba32(255, 255, 255, 255)))
            {
                image.SaveAsPng(imagePath);
            }

            var seedPayload = new TitleResearchExtractionResponse
            {
                SchemaVersion = "1.0",
                ParcelId = "P-1",
                Records =
                [
                    new TitleResearchRecord
                    {
                        Instrument = "WD",
                        Reception = "123",
                        FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                        {
                            ["instrument"] = new TitleResearchBoundingBox { Page = 1, X = 0.1, Y = 0.1, Width = 0.2, Height = 0.2 }
                        }
                    }
                ]
            };
            File.WriteAllText(parsedJsonPath, JsonSerializer.Serialize(seedPayload));

            var services = new ServiceCollection();
            services.AddTextExtractionCore();
            using var provider = services.BuildServiceProvider();
            var pipeline = provider.GetRequiredService<ITextExtractionPipeline>();

            var result = await pipeline.RunAsync(new TextExtractionRunOptions
            {
                InputDirectory = inputDirectory,
                OutputDirectory = outputDirectory,
                ParsedJsonPath = parsedJsonPath,
                WriteOverlays = true,
                WriteXlsx = true
            });

            Assert.IsFalse(result.IsFailure, result.FailureReason);

            var parsedOutputPath = Path.Combine(outputDirectory, "parsed_output.json");
            var runsheetCsvPath = Path.Combine(outputDirectory, "runsheet.csv");
            var runsheetXlsxPath = Path.Combine(outputDirectory, "runsheet.xlsx");
            var manifestPath = Path.Combine(outputDirectory, "image_manifest.json");
            var overlayPath = Path.Combine(outputDirectory, "bbox_overlays", "123_page001_bbox.png");

            Assert.IsTrue(File.Exists(parsedOutputPath));
            Assert.IsTrue(File.Exists(runsheetCsvPath));
            Assert.IsTrue(File.Exists(runsheetXlsxPath));
            Assert.IsTrue(File.Exists(manifestPath));
            Assert.IsTrue(File.Exists(overlayPath));

            using var document = JsonDocument.Parse(File.ReadAllText(parsedOutputPath));
            Assert.IsTrue(document.RootElement.TryGetProperty("records", out var records));
            Assert.AreEqual(1, records.GetArrayLength());
            Assert.AreEqual("WD", records[0].GetProperty("instrument").GetString());
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
