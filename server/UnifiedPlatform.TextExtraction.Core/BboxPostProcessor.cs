public static class BboxPostProcessor
{
    private const double Epsilon = 1e-6;

    public static BboxPostProcessResult NormalizePayloadFieldBboxes(TitleResearchExtractionResponse? payload)
    {
        if (payload is null || payload.Records.Count == 0)
        {
            return new BboxPostProcessResult(payload, []);
        }

        var preferredMode = InferPreferredCoordMode(payload.Records);
        var warnings = new List<string>();
        var records = new List<TitleResearchRecord>(payload.Records.Count);

        for (var recordIndex = 0; recordIndex < payload.Records.Count; recordIndex++)
        {
            var record = payload.Records[recordIndex];
            if (record.FieldBoundingBoxes is null || record.FieldBoundingBoxes.Count == 0)
            {
                records.Add(record);
                continue;
            }

            var normalizedBoxes = new Dictionary<string, TitleResearchBoundingBox?>(StringComparer.OrdinalIgnoreCase);
            var recordHasNormalizedBoxes = RecordContainsNormalizedBoxes(record.FieldBoundingBoxes);

            foreach (var (fieldName, rawBox) in record.FieldBoundingBoxes)
            {
                var normalized = NormalizeSingleBox(
                    rawBox,
                    preferredMode,
                    recordHasNormalizedBoxes);

                if (normalized.Box is not null)
                {
                    normalizedBoxes[fieldName] = normalized.Box;
                    if (!string.IsNullOrWhiteSpace(normalized.Note))
                    {
                        warnings.Add($"record {recordIndex + 1} field '{fieldName}': {normalized.Note}");
                    }
                    continue;
                }

                normalizedBoxes[fieldName] = rawBox;
            }

            records.Add(record with
            {
                FieldBoundingBoxes = normalizedBoxes
            });
        }

        return new BboxPostProcessResult(payload with { Records = records }, warnings);
    }

    private static string InferPreferredCoordMode(IReadOnlyList<TitleResearchRecord> records)
    {
        var normalizedVotes = 0;
        var scale1000Votes = 0;

        foreach (var record in records)
        {
            if (record.FieldBoundingBoxes is null)
            {
                continue;
            }

            foreach (var box in record.FieldBoundingBoxes.Values)
            {
                if (box is null)
                {
                    continue;
                }

                if (IsNormalized(box))
                {
                    normalizedVotes++;
                    continue;
                }

                if (IsScale1000Strict(box))
                {
                    scale1000Votes++;
                }
            }
        }

        return scale1000Votes > normalizedVotes ? "scale1000" : "normalized";
    }

    private static bool RecordContainsNormalizedBoxes(Dictionary<string, TitleResearchBoundingBox?> fieldBboxes)
    {
        foreach (var box in fieldBboxes.Values)
        {
            if (box is not null && IsNormalized(box))
            {
                return true;
            }
        }

        return false;
    }

    private static (TitleResearchBoundingBox? Box, string? Note) NormalizeSingleBox(
        TitleResearchBoundingBox? rawBox,
        string preferredMode,
        bool recordHasNormalizedBoxes)
    {
        if (rawBox is null)
        {
            return (null, null);
        }

        var page = rawBox.Page < 1 ? 1 : rawBox.Page;

        if (IsNormalized(rawBox))
        {
            return (rawBox with { Page = page }, null);
        }

        var candidate = CreateNormalizedCandidate(rawBox, page);

        if (!IsNormalized(candidate))
        {
            return (null, null);
        }

        var isScale1000 = IsScale1000Strict(rawBox);
        var isMixedScale1000 = IsScale1000Mixed(rawBox);
        var preferScale1000 = preferredMode == "scale1000";
        var hasNormalizedOutlier = isScale1000 && recordHasNormalizedBoxes;

        var note = GetNormalizationNote(preferScale1000, isScale1000, isMixedScale1000, hasNormalizedOutlier);
        return note is null ? (null, null) : (candidate, note);
    }

    private static bool IsNormalized(TitleResearchBoundingBox box)
    {
        if (box.X < 0 || box.Y < 0 || box.Width <= 0 || box.Height <= 0)
        {
            return false;
        }

        if (box.X > 1 + Epsilon || box.Y > 1 + Epsilon)
        {
            return false;
        }

        if (box.Width > 1 + Epsilon || box.Height > 1 + Epsilon)
        {
            return false;
        }

        if (box.X + box.Width > 1 + Epsilon || box.Y + box.Height > 1 + Epsilon)
        {
            return false;
        }

        return true;
    }

    private static bool IsScale1000Strict(TitleResearchBoundingBox box)
    {
        if (!TryGetScale1000Values(box, out var values))
        {
            return false;
        }

        return values.All(value => value > 1);
    }

    private static bool IsScale1000Mixed(TitleResearchBoundingBox box)
    {
        if (!TryGetScale1000Values(box, out var values))
        {
            return false;
        }

        return values.Any(value => value > 1) && values.Any(value => value <= 1);
    }

    private static TitleResearchBoundingBox CreateNormalizedCandidate(TitleResearchBoundingBox rawBox, int page)
    {
        var x = rawBox.X > 1 ? rawBox.X / 1000.0 : rawBox.X;
        var y = rawBox.Y > 1 ? rawBox.Y / 1000.0 : rawBox.Y;
        var width = rawBox.Width > 1 ? rawBox.Width / 1000.0 : rawBox.Width;
        var height = rawBox.Height > 1 ? rawBox.Height / 1000.0 : rawBox.Height;
        double? x1 = rawBox.X1 is null ? null : rawBox.X1.Value > 1 ? rawBox.X1.Value / 1000.0 : rawBox.X1.Value;
        double? y1 = rawBox.Y1 is null ? null : rawBox.Y1.Value > 1 ? rawBox.Y1.Value / 1000.0 : rawBox.Y1.Value;
        double? x2 = rawBox.X2 is null ? null : rawBox.X2.Value > 1 ? rawBox.X2.Value / 1000.0 : rawBox.X2.Value;
        double? y2 = rawBox.Y2 is null ? null : rawBox.Y2.Value > 1 ? rawBox.Y2.Value / 1000.0 : rawBox.Y2.Value;

        return new TitleResearchBoundingBox
        {
            Page = page,
            X = x,
            Y = y,
            Width = width,
            Height = height,
            X1 = x1,
            Y1 = y1,
            X2 = x2,
            Y2 = y2
        };
    }

    private static string? GetNormalizationNote(
        bool preferScale1000,
        bool isScale1000,
        bool isMixedScale1000,
        bool hasNormalizedOutlier)
    {
        if (preferScale1000 && isScale1000)
        {
            return "normalized from scale1000 coordinates";
        }

        if (isMixedScale1000)
        {
            return "normalized from mixed scale1000 coordinates";
        }

        if (hasNormalizedOutlier)
        {
            return "normalized from scale1000 outlier coordinates";
        }

        if (preferScale1000)
        {
            return "normalized with scale1000 fallback";
        }

        return null;
    }

    private static bool TryGetScale1000Values(TitleResearchBoundingBox box, out double[] values)
    {
        values = [box.X, box.Y, box.Width, box.Height];
        if (values.Any(value => value < 0 || value > 1000 + Epsilon))
        {
            return false;
        }

        if (box.X + box.Width > 1000 + Epsilon || box.Y + box.Height > 1000 + Epsilon)
        {
            return false;
        }

        return true;
    }
}

public sealed record BboxPostProcessResult(TitleResearchExtractionResponse? Payload, IReadOnlyList<string> Warnings);
