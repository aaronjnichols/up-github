using System.Text.Json.Nodes;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test.Common;

[TestClass]
public class HtmlToProseMirrorConverterTests
{
    [TestMethod]
    public void Convert_NullOrEmpty_ReturnsEmptyDoc()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert(null));

        Assert.AreEqual("doc", json["type"]?.GetValue<string>());
        Assert.AreEqual(0, json["content"]?.AsArray().Count);
    }

    [TestMethod]
    public void Convert_SimpleParagraph_ReturnsParagraphNode()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<p>Hello world</p>"));
        var paragraph = json["content"]!.AsArray()[0]!.AsObject();

        Assert.AreEqual("paragraph", paragraph["type"]?.GetValue<string>());
        Assert.AreEqual("Hello world", paragraph["content"]!.AsArray()[0]!["text"]?.GetValue<string>());
    }

    [TestMethod]
    public void Convert_BoldAndItalic_ReturnsCorrectMarks()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<p><strong>Bold</strong><em>Italic</em></p>"));
        var content = json["content"]!.AsArray()[0]!["content"]!.AsArray();

        Assert.AreEqual("bold", content[0]!["marks"]!.AsArray()[0]!["type"]?.GetValue<string>());
        Assert.AreEqual("italic", content[1]!["marks"]!.AsArray()[0]!["type"]?.GetValue<string>());
    }

    [TestMethod]
    public void Convert_LinkTag_IncludesHrefAndTarget()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<p><a href='https://example.com'>Example</a></p>"));
        var linkMark = json["content"]!.AsArray()[0]!["content"]!.AsArray()[0]!["marks"]!.AsArray()[0]!.AsObject();

        Assert.AreEqual("link", linkMark["type"]?.GetValue<string>());
        Assert.AreEqual("https://example.com", linkMark["attrs"]!["href"]?.GetValue<string>());
        Assert.AreEqual("_blank", linkMark["attrs"]!["target"]?.GetValue<string>());
    }

    [TestMethod]
    public void Convert_UnorderedList_ReturnsBulletList()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<ul><li>One</li><li>Two</li></ul>"));
        var list = json["content"]!.AsArray()[0]!.AsObject();

        Assert.AreEqual("bulletList", list["type"]?.GetValue<string>());
        Assert.AreEqual(2, list["content"]!.AsArray().Count);
    }

    [TestMethod]
    public void Convert_OrderedList_ReturnsOrderedList()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<ol><li>One</li></ol>"));

        Assert.AreEqual("orderedList", json["content"]!.AsArray()[0]!["type"]?.GetValue<string>());
    }

    [TestMethod]
    public void Convert_Heading1Through3_SetsCorrectLevel()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<h1>A</h1><h2>B</h2><h3>C</h3>"));
        var content = json["content"]!.AsArray();

        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, content.Select(node => node!["attrs"]!["level"]!.GetValue<int>()).ToArray());
    }

    [TestMethod]
    public void Convert_Blockquote_ReturnsBlockquoteNode()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<blockquote><p>Quoted</p></blockquote>"));

        Assert.AreEqual("blockquote", json["content"]!.AsArray()[0]!["type"]?.GetValue<string>());
    }

    [TestMethod]
    public void Convert_LineBreak_ReturnsHardBreak()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<p>Hello<br>World</p>"));
        var content = json["content"]!.AsArray()[0]!["content"]!.AsArray();

        Assert.AreEqual("hardBreak", content[1]!["type"]?.GetValue<string>());
    }

    [TestMethod]
    public void Convert_NestedDivs_UnwrapsCorrectly()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("<div><div>Nested text</div></div>"));

        Assert.AreEqual("paragraph", json["content"]!.AsArray()[0]!["type"]?.GetValue<string>());
        Assert.AreEqual("Nested text", json["content"]!.AsArray()[0]!["content"]!.AsArray()[0]!["text"]?.GetValue<string>());
    }

    [TestMethod]
    public void Convert_RealOutlookEmail_DoesNotThrow()
    {
        const string html = "<html><body><div>Hello</div><table><tr><td>World</td></tr></table><div id='Signature'>Signature</div></body></html>";

        var json = Parse(HtmlToProseMirrorConverter.Convert(html));

        Assert.IsTrue(json["content"]!.AsArray().Count > 0);
    }

    [TestMethod]
    public void Convert_PlainTextBody_WrapsInParagraph()
    {
        var json = Parse(HtmlToProseMirrorConverter.Convert("Just text"));

        Assert.AreEqual("paragraph", json["content"]!.AsArray()[0]!["type"]?.GetValue<string>());
        Assert.AreEqual("Just text", json["content"]!.AsArray()[0]!["content"]!.AsArray()[0]!["text"]?.GetValue<string>());
    }

    private static JsonObject Parse(string json)
    {
        return JsonNode.Parse(json)!.AsObject();
    }
}
