using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Text.Json.Serialization;
using UnifiedPlatform.Common.Services.TextExtraction;

public static class ImageRequestPreparationPolicies
{
    public const string AutoOptimizeRetry = "auto_optimize_retry";
    public const string SkipWithError = "skip_with_error";
    public const string HardFailRun = "hard_fail_run";

    public const string OnlyWhenOversize = "only_when_oversize";
    public const string AlwaysStandardize = "always_standardize";
    public const string NeverTransform = "never_transform";

    public static bool IsValidOversizePolicy(string value) =>
        value is AutoOptimizeRetry or SkipWithError or HardFailRun;

    public static bool IsValidOptimizationScope(string value) =>
        value is OnlyWhenOversize or AlwaysStandardize or NeverTransform;
}

public sealed class ImagePreparationError(string message, ImagePreparationDiagnostics diagnostics) : Exception(message)
{
    public ImagePreparationDiagnostics Diagnostics { get; } = diagnostics;
}

public sealed record PreparedImage(
    string ImagePath,
    TextExtractionImage Image,
    ImagePreparationDiagnostics Diagnostics);

public sealed class ImagePreparationDiagnostics
{
    [JsonPropertyName("image_path")]
    public string ImagePath { get; init; } = string.Empty;

    [JsonPropertyName("original_mime_type")]
    public string OriginalMimeType { get; init; } = "application/octet-stream";

    [JsonPropertyName("original_bytes")]
    public int OriginalBytes { get; init; }

    [JsonPropertyName("estimated_base64_bytes")]
    public int EstimatedBase64Bytes { get; init; }

    [JsonPropertyName("max_bytes")]
    public int MaxBytes { get; init; }

    [JsonPropertyName("oversize_policy")]
    public string OversizePolicy { get; init; } = ImageRequestPreparationPolicies.AutoOptimizeRetry;

    [JsonPropertyName("optimization_scope")]
    public string OptimizationScope { get; init; } = ImageRequestPreparationPolicies.OnlyWhenOversize;

    [JsonPropertyName("steps")]
    public List<ImagePreparationStep> Steps { get; init; } = [];

    [JsonPropertyName("final_mime_type")]
    public string? FinalMimeType { get; set; }

    [JsonPropertyName("final_bytes")]
    public int? FinalBytes { get; set; }

    [JsonPropertyName("final_estimated_base64_bytes")]
    public int? FinalEstimatedBase64Bytes { get; set; }

    [JsonPropertyName("disposition")]
    public string? Disposition { get; set; }

    [JsonPropertyName("error_reason")]
    public string? ErrorReason { get; set; }
}

public sealed record ImagePreparationStep(
    [property: JsonPropertyName("action")]
    string Action,
    [property: JsonPropertyName("mime_type")]
    string MimeType,
    [property: JsonPropertyName("bytes")]
    int Bytes,
    [property: JsonPropertyName("quality")]
    int? Quality = null,
    [property: JsonPropertyName("scale")]
    double? Scale = null);

public static class ImageRequestPreparation
{
    private static readonly int[] JpegQualityLadder = [90, 80, 70, 60, 50];
    private static readonly double[] DownscaleLadder = [0.85, 0.7, 0.55];

    public static PreparedImage PrepareImageForRequest(
        string imagePath,
        string oversizePolicy,
        string optimizationScope,
        int maxBytes)
    {
        var originalBytes = File.ReadAllBytes(imagePath);
        var originalMimeType = MimeTypes.FromFilePath(imagePath);

        var diagnostics = new ImagePreparationDiagnostics
        {
            ImagePath = imagePath,
            OriginalMimeType = originalMimeType,
            OriginalBytes = originalBytes.Length,
            EstimatedBase64Bytes = EstimateBase64Size(originalBytes.Length),
            MaxBytes = maxBytes,
            OversizePolicy = oversizePolicy,
            OptimizationScope = optimizationScope
        };

        var shouldOptimize = optimizationScope == ImageRequestPreparationPolicies.AlwaysStandardize ||
            (optimizationScope == ImageRequestPreparationPolicies.OnlyWhenOversize && originalBytes.Length > maxBytes);

        if (!shouldOptimize)
        {
            if (originalBytes.Length <= maxBytes)
            {
                diagnostics.FinalMimeType = originalMimeType;
                diagnostics.FinalBytes = originalBytes.Length;
                diagnostics.FinalEstimatedBase64Bytes = EstimateBase64Size(originalBytes.Length);
                diagnostics.Disposition = "sent";

                return new PreparedImage(
                    imagePath,
                    new TextExtractionImage { Data = originalBytes, MediaType = originalMimeType },
                    diagnostics);
            }

            throw CreateOversizeError(
                oversizePolicy,
                diagnostics,
                "Image exceeds configured max size and optimization is disabled.",
                "too_large_without_optimization");
        }

        var optimized = OptimizeImageBytes(
            originalBytes,
            originalMimeType,
            maxBytes,
            diagnostics);

        diagnostics.FinalMimeType = optimized.MediaType;
        diagnostics.FinalBytes = optimized.Data.Length;
        diagnostics.FinalEstimatedBase64Bytes = EstimateBase64Size(optimized.Data.Length);

        if (optimized.Data.Length <= maxBytes)
        {
            diagnostics.Disposition = diagnostics.Steps.Count > 0 ? "optimized_and_sent" : "sent";
            return new PreparedImage(imagePath, optimized, diagnostics);
        }

        throw CreateOversizeError(
            oversizePolicy,
            diagnostics,
            "Image remains oversized after optimization attempts.",
            "too_large_after_optimization");
    }

    public static bool IsInputTooLargeErrorText(string errorText)
    {
        var lowered = errorText.ToLowerInvariant();
        var terms = new[]
        {
            "too large",
            "too big",
            "maximum limit",
            "request entity too large",
            "payload too large",
            "exceeds limit",
            "image size",
            "max image"
        };

        return terms.Any(lowered.Contains);
    }

    private static ImagePreparationError CreateOversizeError(
        string oversizePolicy,
        ImagePreparationDiagnostics diagnostics,
        string reason,
        string disposition)
    {
        diagnostics.Disposition = disposition;
        diagnostics.ErrorReason = reason;

        if (!ImageRequestPreparationPolicies.IsValidOversizePolicy(oversizePolicy))
        {
            diagnostics.ErrorReason = $"{reason} Unknown oversize policy: {oversizePolicy}.";
        }

        return new ImagePreparationError(reason, diagnostics);
    }

    private static TextExtractionImage OptimizeImageBytes(
        byte[] imageBytes,
        string originalMimeType,
        int maxBytes,
        ImagePreparationDiagnostics diagnostics)
    {
        try
        {
            using var loaded = Image.Load<Rgba32>(imageBytes);
            var bestMediaType = originalMimeType;
            var bestBytes = imageBytes;

            if (originalMimeType == "image/png")
            {
                var pngCandidate = EncodePng(loaded);
                AppendStep(diagnostics, "png_optimize", "image/png", pngCandidate.Length);
                UpdateBestCandidate(ref bestMediaType, ref bestBytes, "image/png", pngCandidate);
                if (pngCandidate.Length <= maxBytes)
                {
                    return new TextExtractionImage { Data = pngCandidate, MediaType = "image/png" };
                }
            }

            using var jpegSource = loaded.CloneAs<Rgb24>();
            foreach (var quality in JpegQualityLadder)
            {
                var jpegCandidate = EncodeJpeg(jpegSource, quality);
                AppendStep(diagnostics, "jpeg_reencode", "image/jpeg", jpegCandidate.Length, quality, 1.0);
                UpdateBestCandidate(ref bestMediaType, ref bestBytes, "image/jpeg", jpegCandidate);
                if (jpegCandidate.Length <= maxBytes)
                {
                    return new TextExtractionImage { Data = jpegCandidate, MediaType = "image/jpeg" };
                }
            }

            foreach (var scale in DownscaleLadder)
            {
                var width = Math.Max(1, (int)Math.Round(jpegSource.Width * scale));
                var height = Math.Max(1, (int)Math.Round(jpegSource.Height * scale));
                using var resized = jpegSource.Clone(context => context.Resize(width, height));

                foreach (var quality in JpegQualityLadder)
                {
                    var jpegCandidate = EncodeJpeg(resized, quality);
                    AppendStep(diagnostics, "jpeg_reencode", "image/jpeg", jpegCandidate.Length, quality, scale);
                    UpdateBestCandidate(ref bestMediaType, ref bestBytes, "image/jpeg", jpegCandidate);
                    if (jpegCandidate.Length <= maxBytes)
                    {
                        return new TextExtractionImage { Data = jpegCandidate, MediaType = "image/jpeg" };
                    }
                }
            }

            return new TextExtractionImage { Data = bestBytes, MediaType = bestMediaType };
        }
        catch
        {
            diagnostics.Steps.Add(new ImagePreparationStep(
                Action: "decode_failed",
                MimeType: originalMimeType,
                Bytes: imageBytes.Length));

            return new TextExtractionImage { Data = imageBytes, MediaType = originalMimeType };
        }
    }

    private static byte[] EncodePng(Image<Rgba32> image)
    {
        using var stream = new MemoryStream();
        image.SaveAsPng(stream, new PngEncoder
        {
            CompressionLevel = PngCompressionLevel.BestCompression
        });
        return stream.ToArray();
    }

    private static byte[] EncodeJpeg(Image<Rgb24> image, int quality)
    {
        using var stream = new MemoryStream();
        image.SaveAsJpeg(stream, new JpegEncoder
        {
            Quality = quality,
            Interleaved = true
        });
        return stream.ToArray();
    }

    private static void AppendStep(
        ImagePreparationDiagnostics diagnostics,
        string action,
        string mimeType,
        int bytes,
        int? quality = null,
        double? scale = null)
    {
        diagnostics.Steps.Add(new ImagePreparationStep(
            Action: action,
            MimeType: mimeType,
            Bytes: bytes,
            Quality: quality,
            Scale: scale));
    }

    private static void UpdateBestCandidate(
        ref string bestMediaType,
        ref byte[] bestBytes,
        string candidateMediaType,
        byte[] candidateBytes)
    {
        if (candidateBytes.Length < bestBytes.Length)
        {
            bestMediaType = candidateMediaType;
            bestBytes = candidateBytes;
        }
    }

    private static int EstimateBase64Size(int byteCount) =>
        ((byteCount + 2) / 3) * 4;
}
