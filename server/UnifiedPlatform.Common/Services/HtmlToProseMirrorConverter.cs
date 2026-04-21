using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using HtmlAgilityPack;

namespace UnifiedPlatform.Common.Services;

public static class HtmlToProseMirrorConverter
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private static readonly HashSet<string> InlineElements =
    [
        "#text",
        "a",
        "b",
        "br",
        "em",
        "font",
        "i",
        "span",
        "strong",
        "u"
    ];
    private static readonly HashSet<string> SignatureClasses =
    [
        "gmail_signature",
        "x_signature"
    ];

    public static string Convert(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return SerializeDocument([]);
        }

        try
        {
            var document = new HtmlDocument();
            document.LoadHtml(html);

            RemoveNodes(document);

            var root = document.DocumentNode.SelectSingleNode("//body") ?? document.DocumentNode;
            var content = ProcessBlockChildren(root, []);
            if (content.Count == 0)
            {
                return SerializeDocument(CreateFallbackParagraph(document.DocumentNode.InnerText));
            }

            return SerializeDocument(content);
        }
        catch
        {
            return SerializeDocument(CreateFallbackParagraph(StripTags(html)));
        }
    }

    private static void RemoveNodes(HtmlDocument document)
    {
        var removableNodes = document.DocumentNode.SelectNodes("//script|//style|//iframe|//object|//embed|//form|//link|//meta");
        if (removableNodes != null)
        {
            foreach (var node in removableNodes.ToList())
            {
                node.Remove();
            }
        }

        foreach (var node in document.DocumentNode.Descendants().ToList())
        {
            var eventAttrs = node.Attributes
                .Where(attr => attr.Name.StartsWith("on", StringComparison.OrdinalIgnoreCase))
                .ToList();
            foreach (var attr in eventAttrs)
            {
                node.Attributes.Remove(attr);
            }
        }

        var signatureNodes = document.DocumentNode
            .Descendants()
            .Where(node =>
                string.Equals(node.Id, "Signature", StringComparison.OrdinalIgnoreCase)
                || SignatureClasses.Any(signatureClass =>
                    node.GetClasses().Any(existingClass =>
                        string.Equals(existingClass, signatureClass, StringComparison.OrdinalIgnoreCase))))
            .ToList();

        foreach (var node in signatureNodes)
        {
            node.Remove();
        }
    }

    private static List<JsonObject> ProcessBlockChildren(HtmlNode parent, IReadOnlyList<JsonObject> marks)
    {
        var blocks = new List<JsonObject>();
        var inlineBuffer = new List<JsonObject>();

        foreach (var child in parent.ChildNodes)
        {
            if (ShouldIgnoreNode(child))
            {
                continue;
            }

            if (IsInlineNode(child))
            {
                inlineBuffer.AddRange(ProcessInlineNode(child, marks));
                continue;
            }

            FlushInlineBuffer(blocks, inlineBuffer);
            blocks.AddRange(ProcessBlockNode(child, marks));
        }

        FlushInlineBuffer(blocks, inlineBuffer);
        return blocks;
    }

    private static IEnumerable<JsonObject> ProcessBlockNode(HtmlNode node, IReadOnlyList<JsonObject> marks)
    {
        var nodeName = node.Name.ToLowerInvariant();

        return nodeName switch
        {
            "p" => WrapSingleNode("paragraph", ProcessInlineChildren(node, marks)),
            "h1" => WrapSingleNode("heading", ProcessInlineChildren(node, marks), new JsonObject { ["level"] = 1 }),
            "h2" => WrapSingleNode("heading", ProcessInlineChildren(node, marks), new JsonObject { ["level"] = 2 }),
            "h3" => WrapSingleNode("heading", ProcessInlineChildren(node, marks), new JsonObject { ["level"] = 3 }),
            "ul" => WrapList("bulletList", node, marks),
            "ol" => WrapList("orderedList", node, marks),
            "blockquote" => WrapSingleNode("blockquote", ProcessBlockChildren(node, marks)),
            "hr" => [new JsonObject { ["type"] = "horizontalRule" }],
            "li" => WrapListItem(node, marks),
            _ => ProcessBlockChildren(node, marks)
        };
    }

    private static List<JsonObject> ProcessInlineChildren(HtmlNode parent, IReadOnlyList<JsonObject> marks)
    {
        var result = new List<JsonObject>();
        foreach (var child in parent.ChildNodes)
        {
            if (ShouldIgnoreNode(child))
            {
                continue;
            }

            result.AddRange(ProcessInlineNode(child, marks));
        }

        return result;
    }

    private static IEnumerable<JsonObject> ProcessInlineNode(HtmlNode node, IReadOnlyList<JsonObject> marks)
    {
        if (node.NodeType == HtmlNodeType.Text)
        {
            var text = NormalizeText(node.InnerText);
            if (string.IsNullOrWhiteSpace(text))
            {
                return [];
            }

            var textNode = new JsonObject
            {
                ["type"] = "text",
                ["text"] = text
            };

            if (marks.Count > 0)
            {
                var markArray = new JsonArray();
                foreach (var mark in marks)
                {
                    markArray.Add(mark.DeepClone());
                }

                textNode["marks"] = markArray;
            }

            return [textNode];
        }

        var nodeName = node.Name.ToLowerInvariant();
        return nodeName switch
        {
            "br" => [new JsonObject { ["type"] = "hardBreak" }],
            "strong" or "b" => ProcessInlineChildren(node, AddMark(marks, new JsonObject { ["type"] = "bold" })),
            "em" or "i" => ProcessInlineChildren(node, AddMark(marks, new JsonObject { ["type"] = "italic" })),
            "u" => ProcessInlineChildren(node, AddMark(marks, new JsonObject { ["type"] = "underline" })),
            "a" => ProcessInlineChildren(node, AddLinkMark(marks, node.GetAttributeValue("href", null))),
            _ => ProcessInlineChildren(node, marks)
        };
    }

    private static IEnumerable<JsonObject> WrapList(string type, HtmlNode node, IReadOnlyList<JsonObject> marks)
    {
        var items = node.ChildNodes
            .Where(child => child.Name.Equals("li", StringComparison.OrdinalIgnoreCase))
            .SelectMany(child => WrapListItem(child, marks))
            .ToList();

        if (items.Count == 0)
        {
            return [];
        }

        return
        [
            new JsonObject
            {
                ["type"] = type,
                ["content"] = ToJsonArray(items)
            }
        ];
    }

    private static IEnumerable<JsonObject> WrapListItem(HtmlNode node, IReadOnlyList<JsonObject> marks)
    {
        var content = ProcessBlockChildren(node, marks);
        if (content.Count == 0)
        {
            return [];
        }

        return
        [
            new JsonObject
            {
                ["type"] = "listItem",
                ["content"] = ToJsonArray(content)
            }
        ];
    }

    private static IEnumerable<JsonObject> WrapSingleNode(string type, List<JsonObject> content, JsonObject? attrs = null)
    {
        if (content.Count == 0 || content.All(IsIgnorableInlineNode))
        {
            return [];
        }

        var node = new JsonObject
        {
            ["type"] = type,
            ["content"] = ToJsonArray(content)
        };
        if (attrs != null)
        {
            node["attrs"] = attrs;
        }

        return [node];
    }

    private static void FlushInlineBuffer(List<JsonObject> blocks, List<JsonObject> inlineBuffer)
    {
        if (inlineBuffer.Count == 0)
        {
            return;
        }

        var paragraph = WrapSingleNode("paragraph", [.. inlineBuffer]).FirstOrDefault();
        if (paragraph != null)
        {
            blocks.Add(paragraph);
        }

        inlineBuffer.Clear();
    }

    private static IReadOnlyList<JsonObject> AddMark(IReadOnlyList<JsonObject> marks, JsonObject mark)
    {
        return [.. marks, mark];
    }

    private static IReadOnlyList<JsonObject> AddLinkMark(IReadOnlyList<JsonObject> marks, string? href)
    {
        if (string.IsNullOrWhiteSpace(href))
        {
            return marks;
        }

        return AddMark(marks, new JsonObject
        {
            ["type"] = "link",
            ["attrs"] = new JsonObject
            {
                ["href"] = href,
                ["target"] = "_blank"
            }
        });
    }

    private static bool ShouldIgnoreNode(HtmlNode node)
    {
        return node.NodeType == HtmlNodeType.Comment
            || node.NodeType == HtmlNodeType.Document
            || node.Name.Equals("script", StringComparison.OrdinalIgnoreCase)
            || node.Name.Equals("style", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsInlineNode(HtmlNode node)
    {
        return node.NodeType == HtmlNodeType.Text || InlineElements.Contains(node.Name.ToLowerInvariant());
    }

    private static bool IsIgnorableInlineNode(JsonObject node)
    {
        if (node["type"]?.GetValue<string>() == "text")
        {
            return string.IsNullOrWhiteSpace(node["text"]?.GetValue<string>());
        }

        return false;
    }

    private static JsonArray ToJsonArray(IEnumerable<JsonObject> nodes)
    {
        var array = new JsonArray();
        foreach (var node in nodes)
        {
            array.Add(node);
        }

        return array;
    }

    private static List<JsonObject> CreateFallbackParagraph(string? text)
    {
        var normalized = NormalizeText(text);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return [];
        }

        return
        [
            new JsonObject
            {
                ["type"] = "paragraph",
                ["content"] = new JsonArray
                {
                    new JsonObject
                    {
                        ["type"] = "text",
                        ["text"] = normalized
                    }
                }
            }
        ];
    }

    private static string SerializeDocument(IEnumerable<JsonObject> content)
    {
        var document = new JsonObject
        {
            ["type"] = "doc",
            ["content"] = ToJsonArray(content)
        };

        return document.ToJsonString(SerializerOptions);
    }

    private static string NormalizeText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var withSpaces = HtmlEntity.DeEntitize(text).Replace('\u00A0', ' ');
        return Regex.Replace(withSpaces, "\\s+", " ").Trim();
    }

    private static string StripTags(string html)
    {
        var withoutTags = Regex.Replace(html, "<[^>]+>", " ");
        return HtmlEntity.DeEntitize(withoutTags);
    }
}
