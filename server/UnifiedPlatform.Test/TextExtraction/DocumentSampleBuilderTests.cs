namespace UnifiedPlatform.Test.TextExtraction;

[TestClass]
public class DocumentSampleBuilderTests
{
    [TestMethod]
    public void BuildSamples_GroupsByPrefixAndSortsLikePython()
    {
        var input = new List<string>
        {
            @"C:\tmp\abc_page001.png",
            @"C:\tmp\105812_page002.png",
            @"C:\tmp\98840_page001.png",
            @"C:\tmp\105812_page001.png"
        };

        var samples = DocumentSampleBuilder.BuildSamples(input);

        Assert.AreEqual(3, samples.Count);
        Assert.AreEqual("98840", samples[0].SampleId);
        Assert.AreEqual("105812", samples[1].SampleId);
        Assert.AreEqual("ABC", samples[2].SampleId);
        Assert.AreEqual(2, samples[1].ImagePaths.Count);
        StringAssert.EndsWith(samples[1].ImagePaths[0], "105812_page001.png");
        StringAssert.EndsWith(samples[1].ImagePaths[1], "105812_page002.png");
    }

    [TestMethod]
    public void BuildSamples_UsesStemWhenNoPageSuffix()
    {
        var input = new List<string>
        {
            @"C:\tmp\recordA.png"
        };

        var samples = DocumentSampleBuilder.BuildSamples(input);

        Assert.AreEqual(1, samples.Count);
        Assert.AreEqual("RECORDA", samples[0].SampleId);
        Assert.AreEqual(1, samples[0].ImagePaths.Count);
    }
}
