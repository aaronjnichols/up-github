namespace UnifiedPlatform.Test.TextExtraction;

[TestClass]
public class ImageFileDiscoveryTests
{
    [TestMethod]
    public void GetImageFiles_MatchesExtensionsCaseInsensitively()
    {
        var tempDirectory = Path.Combine(Path.GetTempPath(), $"image-discovery-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDirectory);

        try
        {
            var pngPath = Path.Combine(tempDirectory, "sampleA.PNG");
            var jpgPath = Path.Combine(tempDirectory, "sampleB.JpG");
            var txtPath = Path.Combine(tempDirectory, "sampleC.txt");
            File.WriteAllText(pngPath, "x");
            File.WriteAllText(jpgPath, "x");
            File.WriteAllText(txtPath, "x");

            var imageFileDiscoveryType = typeof(TitleResearchChunkMerger)
                .Assembly
                .GetType("ImageFileDiscovery", throwOnError: true)!;
            var getImageFilesMethod = imageFileDiscoveryType.GetMethod("GetImageFiles")!;
            var files = (List<string>)getImageFilesMethod.Invoke(null, [tempDirectory])!;

            CollectionAssert.AreEquivalent(new[] { jpgPath, pngPath }, files);
        }
        finally
        {
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, recursive: true);
            }
        }
    }
}
