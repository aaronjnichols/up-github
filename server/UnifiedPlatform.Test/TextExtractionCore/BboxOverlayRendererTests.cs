using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UnifiedPlatform.TextExtraction.Core.Services;

namespace UnifiedPlatform.Test.TextExtractionCore;

[TestClass]
public class BboxOverlayRendererTests
{
    [TestMethod]
    public async Task RenderAsync_DrawsNormalizedScale1000AndPixelBoxes_WithExpectedOutputName()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-overlay-" + Guid.NewGuid().ToString("N"));
        var outputDirectory = Path.Combine(root, "bbox_overlays");
        var imagePath = Path.Combine(root, "sample_page001.png");
        Directory.CreateDirectory(root);

        try
        {
            using (var image = new Image<Rgba32>(100, 100, new Rgba32(255, 255, 255, 255)))
            {
                image.SaveAsPng(imagePath);
            }

            var payload = new TitleResearchExtractionResponse
            {
                Records =
                [
                    new TitleResearchRecord
                    {
                        FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                        {
                            ["instrument"] = new TitleResearchBoundingBox { Page = 1, X = 0.1, Y = 0.1, Width = 0.2, Height = 0.2 },
                            ["book"] = new TitleResearchBoundingBox { Page = 1, X = 500, Y = 100, Width = 200, Height = 200 },
                            ["page"] = new TitleResearchBoundingBox { Page = 1, X = 1200, Y = 60, Width = 40, Height = 30 }
                        }
                    }
                ]
            };

            var renderer = new BboxOverlayRenderer();
            var failures = await renderer.RenderAsync(payload, [imagePath], outputDirectory);

            Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));

            var overlayPath = Path.Combine(outputDirectory, "sample_page001_bbox.png");
            Assert.IsTrue(File.Exists(overlayPath), "Expected native overlay filename `<stem>_bbox.png`.");

            using var overlay = Image.Load<Rgba32>(overlayPath);
            AssertPixelNotWhite(overlay, 10, 10);
            AssertPixelNotWhite(overlay, 50, 10);
            AssertPixelNotWhite(overlay, 99, 60);
            AssertPixelNotWhite(overlay, 10, 2);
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
    public async Task RenderAsync_ClampsOutOfBoundsCoordinates()
    {
        var root = Path.Combine(Path.GetTempPath(), "up-overlay-clamp-" + Guid.NewGuid().ToString("N"));
        var outputDirectory = Path.Combine(root, "bbox_overlays");
        var imagePath = Path.Combine(root, "clamp_page001.png");
        Directory.CreateDirectory(root);

        try
        {
            using (var image = new Image<Rgba32>(100, 100, new Rgba32(255, 255, 255, 255)))
            {
                image.SaveAsPng(imagePath);
            }

            var payload = new TitleResearchExtractionResponse
            {
                Records =
                [
                    new TitleResearchRecord
                    {
                        FieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>
                        {
                            ["instrument"] = new TitleResearchBoundingBox { Page = 1, X = 1200, Y = 95, Width = 100, Height = 30 }
                        }
                    }
                ]
            };

            var renderer = new BboxOverlayRenderer();
            var failures = await renderer.RenderAsync(payload, [imagePath], outputDirectory);
            Assert.AreEqual(0, failures.Count, string.Join(Environment.NewLine, failures));

            var overlayPath = Path.Combine(outputDirectory, "clamp_page001_bbox.png");
            using var overlay = Image.Load<Rgba32>(overlayPath);
            AssertPixelNotWhite(overlay, 99, 95);
            AssertPixelNotWhite(overlay, 99, 99);
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    private static void AssertPixelNotWhite(Image<Rgba32> image, int x, int y)
    {
        var pixel = image[x, y];
        Assert.IsFalse(pixel.R == 255 && pixel.G == 255 && pixel.B == 255, $"Expected non-white pixel at ({x},{y}).");
    }
}
