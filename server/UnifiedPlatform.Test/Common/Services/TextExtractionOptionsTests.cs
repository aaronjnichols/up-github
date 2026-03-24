using UnifiedPlatform.Common.Services.TextExtraction;

namespace UnifiedPlatform.Test.Common.Services;

[TestClass]
public class TextExtractionOptionsTests
{
    [TestMethod]
    public void GetImages_WhenImagesProvided_ReturnsImagesCollection()
    {
        var options = new TextExtractionOptions
        {
            Url = "http://localhost",
            ApiKey = "abc",
            ModelId = "model",
            SystemPrompt = "prompt",
            Images =
            [
                new TextExtractionImage
                {
                    Data = [1, 2, 3],
                    MediaType = "image/png"
                }
            ]
        };

        var images = options.GetImages();

        Assert.AreEqual(1, images.Count);
        CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, images[0].Data);
        Assert.AreEqual("image/png", images[0].MediaType);
    }

    [TestMethod]
    public void GetImages_WhenLegacyImageProvided_ReturnsSingleImage()
    {
        var options = new TextExtractionOptions
        {
            Url = "http://localhost",
            ApiKey = "abc",
            ModelId = "model",
            SystemPrompt = "prompt",
            Image = [4, 5, 6]
        };

        var images = options.GetImages();

        Assert.AreEqual(1, images.Count);
        CollectionAssert.AreEqual(new byte[] { 4, 5, 6 }, images[0].Data);
        Assert.AreEqual("image/png", images[0].MediaType);
    }

    [TestMethod]
    public void GetImages_WhenNoImagesProvided_ReturnsEmptyCollection()
    {
        var options = new TextExtractionOptions
        {
            Url = "http://localhost",
            ApiKey = "abc",
            ModelId = "model",
            SystemPrompt = "prompt"
        };

        var images = options.GetImages();

        Assert.AreEqual(0, images.Count);
    }

    [TestMethod]
    public void RequestTimeoutSeconds_DefaultsTo300()
    {
        var options = new TextExtractionOptions
        {
            Url = "http://localhost",
            ApiKey = "abc",
            ModelId = "model",
            SystemPrompt = "prompt"
        };

        Assert.AreEqual(300, options.RequestTimeoutSeconds);
    }
}
