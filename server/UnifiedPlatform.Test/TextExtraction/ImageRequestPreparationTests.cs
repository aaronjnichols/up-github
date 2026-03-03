using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace UnifiedPlatform.Test.TextExtraction;

[TestClass]
public class ImageRequestPreparationTests
{
    [TestMethod]
    public void PrepareImageForRequest_OptimizesWhenOversized()
    {
        var imagePath = WriteNoisyPng(512, 512);

        try
        {
            var prepared = ImageRequestPreparation.PrepareImageForRequest(
                imagePath,
                ImageRequestPreparationPolicies.AutoOptimizeRetry,
                ImageRequestPreparationPolicies.OnlyWhenOversize,
                400_000);

            Assert.IsTrue(prepared.Diagnostics.OriginalBytes > 400_000);
            Assert.IsNotNull(prepared.Diagnostics.FinalBytes);
            Assert.IsTrue(prepared.Diagnostics.FinalBytes <= 400_000);
            Assert.AreEqual("optimized_and_sent", prepared.Diagnostics.Disposition);
            Assert.IsTrue(prepared.Diagnostics.Steps.Count > 0);
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [TestMethod]
    public void PrepareImageForRequest_ThrowsWhenStillOversizedAfterOptimization()
    {
        var imagePath = WriteNoisyPng(512, 512);

        try
        {
            var ex = Assert.ThrowsExactly<ImagePreparationError>(() =>
                ImageRequestPreparation.PrepareImageForRequest(
                    imagePath,
                    ImageRequestPreparationPolicies.AutoOptimizeRetry,
                    ImageRequestPreparationPolicies.OnlyWhenOversize,
                    2_000));

            Assert.AreEqual("too_large_after_optimization", ex.Diagnostics.Disposition);
            Assert.IsTrue(ex.Diagnostics.Steps.Count > 0);
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [TestMethod]
    public void PrepareImageForRequest_RespectsNeverTransformScope()
    {
        var imagePath = WriteNoisyPng(512, 512);

        try
        {
            var ex = Assert.ThrowsExactly<ImagePreparationError>(() =>
                ImageRequestPreparation.PrepareImageForRequest(
                    imagePath,
                    ImageRequestPreparationPolicies.AutoOptimizeRetry,
                    ImageRequestPreparationPolicies.NeverTransform,
                    10_000));

            Assert.AreEqual("too_large_without_optimization", ex.Diagnostics.Disposition);
            Assert.AreEqual(0, ex.Diagnostics.Steps.Count);
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [TestMethod]
    public void IsInputTooLargeErrorText_ReturnsTrueForKnownPhrases()
    {
        Assert.IsTrue(ImageRequestPreparation.IsInputTooLargeErrorText("The image is too large. Maximum limit is 20MB."));
        Assert.IsFalse(ImageRequestPreparation.IsInputTooLargeErrorText("Random provider failure."));
    }

    private static string WriteNoisyPng(int width, int height)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.png");
        var random = new Random(42);

        using var image = new Image<Rgb24>(width, height);
        image.ProcessPixelRows(accessor =>
        {
            for (var y = 0; y < accessor.Height; y++)
            {
                var row = accessor.GetRowSpan(y);
                for (var x = 0; x < row.Length; x++)
                {
                    row[x] = new Rgb24(
                        (byte)random.Next(0, 256),
                        (byte)random.Next(0, 256),
                        (byte)random.Next(0, 256));
                }
            }
        });

        image.Save(path);
        return path;
    }
}
