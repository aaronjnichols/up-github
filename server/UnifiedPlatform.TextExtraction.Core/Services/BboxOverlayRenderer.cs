using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UnifiedPlatform.TextExtraction.Core.Abstractions;

namespace UnifiedPlatform.TextExtraction.Core.Services;

public sealed class BboxOverlayRenderer : IBboxOverlayRenderer
{
    private static readonly Dictionary<string, Rgba32> FieldColors = new(StringComparer.OrdinalIgnoreCase)
    {
        ["instrument"] = ParseColor("#e63946"),
        ["book"] = ParseColor("#1d3557"),
        ["page"] = ParseColor("#457b9d"),
        ["document_date"] = ParseColor("#2a9d8f"),
        ["filing_date"] = ParseColor("#00a86b"),
        ["grantor"] = ParseColor("#f4a261"),
        ["grantee"] = ParseColor("#e76f51"),
        ["legal_description"] = ParseColor("#7b2cbf")
    };

    private const double Epsilon = 1e-6;

    public Task<IReadOnlyList<string>> RenderAsync(
        TitleResearchExtractionResponse payload,
        IReadOnlyList<string> imagePaths,
        string outputDirectory,
        CancellationToken cancellationToken = default)
    {
        var failures = new List<string>();
        var pageBoxes = CollectPageBoxes(payload);

        Directory.CreateDirectory(outputDirectory);

        for (var index = 0; index < imagePaths.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var imagePath = imagePaths[index];
            if (!File.Exists(imagePath))
            {
                failures.Add($"missing_image:{imagePath}");
                continue;
            }

            var pageNumber = index + 1;
            pageBoxes.TryGetValue(pageNumber, out var boxes);
            boxes ??= [];

            try
            {
                var outputPath = Path.Combine(outputDirectory, $"{Path.GetFileNameWithoutExtension(imagePath)}_bbox.png");
                DrawBoxes(imagePath, boxes, outputPath);
            }
            catch (Exception ex)
            {
                failures.Add($"{Path.GetFileName(imagePath)}: {ex.Message}");
            }
        }

        return Task.FromResult<IReadOnlyList<string>>(failures);
    }

    private static Dictionary<int, List<OverlayBox>> CollectPageBoxes(TitleResearchExtractionResponse payload)
    {
        var grouped = new Dictionary<int, List<OverlayBox>>();

        for (var recordIndex = 0; recordIndex < payload.Records.Count; recordIndex++)
        {
            var record = payload.Records[recordIndex];
            if (record.FieldBoundingBoxes is null)
            {
                continue;
            }

            foreach (var (field, rawBox) in record.FieldBoundingBoxes)
            {
                var box = CoerceBox(rawBox);
                if (box is null)
                {
                    continue;
                }

                if (!grouped.TryGetValue(box.Page, out var pageBoxes))
                {
                    pageBoxes = [];
                    grouped[box.Page] = pageBoxes;
                }

                pageBoxes.Add(new OverlayBox
                {
                    Field = field,
                    RecordIndex = recordIndex + 1,
                    X = box.X,
                    Y = box.Y,
                    Width = box.Width,
                    Height = box.Height,
                    CoordSpace = box.CoordSpace
                });
            }
        }

        return grouped;
    }

    private static BboxCoords? CoerceBox(TitleResearchBoundingBox? rawBox)
    {
        if (rawBox is null)
        {
            return null;
        }

        var page = rawBox.Page;
        if (page < 1)
        {
            return null;
        }

        var x = rawBox.X;
        var y = rawBox.Y;
        var width = rawBox.Width;
        var height = rawBox.Height;

        if (width <= 0 || height <= 0)
        {
            if (rawBox.X1 is null || rawBox.Y1 is null || rawBox.X2 is null || rawBox.Y2 is null)
            {
                return null;
            }

            x = Math.Min(rawBox.X1.Value, rawBox.X2.Value);
            y = Math.Min(rawBox.Y1.Value, rawBox.Y2.Value);
            width = Math.Abs(rawBox.X2.Value - rawBox.X1.Value);
            height = Math.Abs(rawBox.Y2.Value - rawBox.Y1.Value);

            if (width <= 0 || height <= 0)
            {
                return null;
            }
        }

        return new BboxCoords
        {
            Page = page,
            X = x,
            Y = y,
            Width = width,
            Height = height,
            CoordSpace = ClassifyCoordSpace(x, y, width, height)
        };
    }

    private static string ClassifyCoordSpace(double x, double y, double width, double height)
    {
        if (IsNormalized(x, y, width, height))
        {
            return "normalized";
        }

        if (IsScale1000(x, y, width, height))
        {
            return "scale1000";
        }

        return "pixel";
    }

    private static bool IsNormalized(double x, double y, double width, double height)
    {
        if (x < 0 || y < 0 || width <= 0 || height <= 0)
        {
            return false;
        }

        if (x > 1 + Epsilon || y > 1 + Epsilon)
        {
            return false;
        }

        if (width > 1 + Epsilon || height > 1 + Epsilon)
        {
            return false;
        }

        if (x + width > 1 + Epsilon || y + height > 1 + Epsilon)
        {
            return false;
        }

        return true;
    }

    private static bool IsScale1000(double x, double y, double width, double height)
    {
        var values = new[] { x, y, width, height };
        if (values.Any(value => value < 0 || value > 1000 + Epsilon))
        {
            return false;
        }

        if (!values.Any(value => value > 1))
        {
            return false;
        }

        if (x + width > 1000 + Epsilon || y + height > 1000 + Epsilon)
        {
            return false;
        }

        return true;
    }

    private static void DrawBoxes(string imagePath, IReadOnlyList<OverlayBox> boxes, string outputPath)
    {
        using var image = Image.Load<Rgba32>(imagePath);
        var lineWidth = Math.Max(2, (int)Math.Round(Math.Min(image.Width, image.Height) / 400d));

        foreach (var box in boxes)
        {
            var pixelBox = ToPixelBox(box, image.Width, image.Height);
            var color = FieldColors.TryGetValue(box.Field, out var mapped) ? mapped : ParseColor("#ff006e");

            DrawRectangle(image, pixelBox, color, lineWidth);

            var label = $"r{box.RecordIndex}:{box.Field}";
            DrawLabel(image, label, pixelBox.X0, pixelBox.Y0, color);
        }

        image.SaveAsPng(outputPath);
    }

    private static PixelBox ToPixelBox(OverlayBox box, int imageWidth, int imageHeight)
    {
        var x = box.X;
        var y = box.Y;
        var width = box.Width;
        var height = box.Height;

        if (string.Equals(box.CoordSpace, "scale1000", StringComparison.OrdinalIgnoreCase))
        {
            x = x > 1 ? x / 1000d : x;
            y = y > 1 ? y / 1000d : y;
            width = width > 1 ? width / 1000d : width;
            height = height > 1 ? height / 1000d : height;
        }

        if (string.Equals(box.CoordSpace, "pixel", StringComparison.OrdinalIgnoreCase))
        {
            return ClampPixelBox(new PixelBox(
                (int)Math.Round(x),
                (int)Math.Round(y),
                (int)Math.Round(x + width),
                (int)Math.Round(y + height)), imageWidth, imageHeight);
        }

        x = Math.Clamp(x, 0d, 1d);
        y = Math.Clamp(y, 0d, 1d);
        width = Math.Clamp(width, 0d, 1d - x);
        height = Math.Clamp(height, 0d, 1d - y);

        return ClampPixelBox(new PixelBox(
            (int)Math.Round(x * imageWidth),
            (int)Math.Round(y * imageHeight),
            (int)Math.Round((x + width) * imageWidth),
            (int)Math.Round((y + height) * imageHeight)), imageWidth, imageHeight);
    }

    private static PixelBox ClampPixelBox(PixelBox box, int width, int height)
    {
        var x0 = Math.Clamp(box.X0, 0, width - 1);
        var y0 = Math.Clamp(box.Y0, 0, height - 1);
        var x1 = Math.Clamp(box.X1, 0, width - 1);
        var y1 = Math.Clamp(box.Y1, 0, height - 1);

        if (x1 <= x0)
        {
            x1 = Math.Min(width - 1, x0 + 1);
        }

        if (y1 <= y0)
        {
            y1 = Math.Min(height - 1, y0 + 1);
        }

        return new PixelBox(x0, y0, x1, y1);
    }

    private static void DrawRectangle(Image<Rgba32> image, PixelBox box, Rgba32 color, int lineWidth)
    {
        for (var offset = 0; offset < lineWidth; offset++)
        {
            DrawHorizontalLine(image, box.X0, box.X1, box.Y0 + offset, color);
            DrawHorizontalLine(image, box.X0, box.X1, box.Y1 - offset, color);
            DrawVerticalLine(image, box.Y0, box.Y1, box.X0 + offset, color);
            DrawVerticalLine(image, box.Y0, box.Y1, box.X1 - offset, color);
        }
    }

    private static void DrawLabel(Image<Rgba32> image, string label, int anchorX, int anchorY, Rgba32 color)
    {
        const int glyphWidth = 4;
        const int glyphHeight = 6;
        const int horizontalPadding = 6;
        const int verticalPadding = 4;

        var labelWidth = (label.Length * glyphWidth) + horizontalPadding;
        var labelHeight = glyphHeight + verticalPadding;

        var labelX0 = Math.Clamp(anchorX, 0, Math.Max(0, image.Width - labelWidth - 1));
        var labelY0 = Math.Max(0, anchorY - labelHeight - 2);
        var labelX1 = Math.Min(image.Width - 1, labelX0 + labelWidth);
        var labelY1 = Math.Min(image.Height - 1, labelY0 + labelHeight);

        FillRectangle(image, labelX0, labelY0, labelX1, labelY1, color);

        var textColor = new Rgba32(255, 255, 255, 255);
        var cursorX = labelX0 + 3;
        var cursorY = labelY0 + 2;
        foreach (var ch in label)
        {
            DrawPseudoGlyph(image, ch, cursorX, cursorY, textColor);
            cursorX += glyphWidth;
        }
    }

    private static void DrawPseudoGlyph(Image<Rgba32> image, char ch, int x, int y, Rgba32 color)
    {
        var code = (byte)ch;

        for (var row = 0; row < 6; row++)
        {
            for (var col = 0; col < 3; col++)
            {
                var bitIndex = (row * 3 + col) % 8;
                var enabled = ((code >> bitIndex) & 1) == 1;
                if (!enabled)
                {
                    continue;
                }

                var px = x + col;
                var py = y + row;
                if (px >= 0 && py >= 0 && px < image.Width && py < image.Height)
                {
                    image[px, py] = color;
                }
            }
        }
    }

    private static void FillRectangle(Image<Rgba32> image, int x0, int y0, int x1, int y1, Rgba32 color)
    {
        for (var y = y0; y <= y1; y++)
        {
            DrawHorizontalLine(image, x0, x1, y, color);
        }
    }

    private static void DrawHorizontalLine(Image<Rgba32> image, int x0, int x1, int y, Rgba32 color)
    {
        if (y < 0 || y >= image.Height)
        {
            return;
        }

        var start = Math.Max(0, Math.Min(x0, x1));
        var end = Math.Min(image.Width - 1, Math.Max(x0, x1));
        for (var x = start; x <= end; x++)
        {
            image[x, y] = color;
        }
    }

    private static void DrawVerticalLine(Image<Rgba32> image, int y0, int y1, int x, Rgba32 color)
    {
        if (x < 0 || x >= image.Width)
        {
            return;
        }

        var start = Math.Max(0, Math.Min(y0, y1));
        var end = Math.Min(image.Height - 1, Math.Max(y0, y1));
        for (var y = start; y <= end; y++)
        {
            image[x, y] = color;
        }
    }

    private static Rgba32 ParseColor(string hex)
    {
        var value = hex.TrimStart('#');
        if (value.Length != 6)
        {
            return new Rgba32(255, 0, 110, 255);
        }

        var r = Convert.ToByte(value[..2], 16);
        var g = Convert.ToByte(value.Substring(2, 2), 16);
        var b = Convert.ToByte(value.Substring(4, 2), 16);
        return new Rgba32(r, g, b, 255);
    }

    private sealed record OverlayBox
    {
        public string Field { get; init; } = string.Empty;
        public int RecordIndex { get; init; }
        public double X { get; init; }
        public double Y { get; init; }
        public double Width { get; init; }
        public double Height { get; init; }
        public string CoordSpace { get; init; } = "normalized";
    }

    private sealed record BboxCoords
    {
        public int Page { get; init; }
        public double X { get; init; }
        public double Y { get; init; }
        public double Width { get; init; }
        public double Height { get; init; }
        public string CoordSpace { get; init; } = "normalized";
    }

    private readonly record struct PixelBox(int X0, int Y0, int X1, int Y1);
}
