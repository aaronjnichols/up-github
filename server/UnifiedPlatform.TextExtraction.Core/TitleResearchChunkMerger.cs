using System.Globalization;
using System.Text.RegularExpressions;

public static class TitleResearchChunkMerger
{
    private static readonly string[] BoundingBoxFields =
    [
        "instrument",
        "book",
        "page",
        "document_date",
        "filing_date",
        "grantor",
        "grantee",
        "legal_description"
    ];

    private static readonly HashSet<string> EmptyTokens = new(StringComparer.OrdinalIgnoreCase)
    {
        "",
        "n/a",
        "na",
        "null",
        "none"
    };

    private static readonly string[] DateFormats =
    [
        "yyyy-MM-dd",
        "MM/dd/yyyy",
        "MM-dd-yyyy",
        "yyyy/MM/dd",
        "MM/dd/yy",
        "yyyy-MM-dd HH:mm:ss",
        "MM/dd/yyyy HH:mm:ss",
        "MM/dd/yyyy hh:mm:ss tt"
    ];

    private static readonly (string Pattern, string Replacement)[] LegalDescriptionPhraseReplacements =
    [
        (@"\bSOUTHEAST QUARTER OF THE NORTHWEST QUARTER\b", "SENW"),
        (@"\bNORTHEAST QUARTER OF THE SOUTHWEST QUARTER\b", "NESW"),
        (@"\bSOUTHWEST QUARTER OF THE NORTHEAST QUARTER\b", "SWNE"),
        (@"\bNORTHWEST QUARTER OF THE SOUTHEAST QUARTER\b", "NWSE"),
        (@"\bEAST HALF OF THE SOUTHWEST QUARTER\b", "E2SW"),
        (@"\bWEST HALF OF THE SOUTHEAST QUARTER\b", "W2SE"),
        (@"\bSOUTH HALF OF THE NORTHEAST QUARTER\b", "S2NE"),
        (@"\bNORTH HALF OF THE NORTHEAST QUARTER\b", "N2NE"),
        (@"\bEAST HALF OF THE SOUTHEAST QUARTER\b", "E2SE"),
        (@"\bEAST HALF OF THE NORTHWEST QUARTER\b", "E2NW")
    ];

    private static readonly (string Pattern, MatchEvaluator Evaluator)[] LegalDescriptionPatternEvaluators =
    [
        (
            @"\b(SE|NE|SW|NW)\s*1/4\s*(NW|SW|NE|SE)\s*1/4\b",
            match => $"{match.Groups[1].Value.ToUpperInvariant()}{match.Groups[2].Value.ToUpperInvariant()}"
        ),
        (
            @"\b([NSEW])\s*1/2\s*(NE|NW|SE|SW)\s*1/4\b",
            match => $"{match.Groups[1].Value.ToUpperInvariant()}2{match.Groups[2].Value.ToUpperInvariant()}"
        ),
        (
            @"\b([NSEW])\s*1/2\b",
            match => $"{match.Groups[1].Value.ToUpperInvariant()}2"
        )
    ];

    public static TitleResearchExtractionResponse MergeChunkPayloads(
        IReadOnlyList<TitleResearchExtractionResponse> payloads,
        IReadOnlyList<int>? chunkPageOffsets = null)
    {
        if (payloads.Count == 0)
        {
            return new TitleResearchExtractionResponse
            {
                SchemaVersion = "1.0",
                ParcelId = null,
                Records = []
            };
        }

        if (chunkPageOffsets is not null && chunkPageOffsets.Count != payloads.Count)
        {
            throw new ArgumentException("chunkPageOffsets must match payload count.", nameof(chunkPageOffsets));
        }

        var schemaVersion = payloads
            .Select(payload => NormalizeText(payload.SchemaVersion))
            .FirstOrDefault(value => value is not null) ?? "1.0";

        var parcelId = payloads
            .Select(payload => NormalizeText(payload.ParcelId))
            .FirstOrDefault(value => value is not null);

        var pageOffsets = chunkPageOffsets?.ToArray() ?? Enumerable.Repeat(0, payloads.Count).ToArray();
        var candidates = new List<Candidate>();
        for (var chunkIndex = 0; chunkIndex < payloads.Count; chunkIndex++)
        {
            var pageOffset = pageOffsets[chunkIndex];
            foreach (var record in payloads[chunkIndex].Records)
            {
                candidates.Add(new Candidate(
                    chunkIndex,
                    CoerceRecord(record),
                    CoerceFieldBoundingBoxes(record, pageOffset)));
            }
        }

        if (candidates.Count == 0)
        {
            return new TitleResearchExtractionResponse
            {
                SchemaVersion = schemaVersion,
                ParcelId = parcelId,
                Records = []
            };
        }

        var merged = MergeRecordCandidates(candidates);
        return new TitleResearchExtractionResponse
        {
            SchemaVersion = schemaVersion,
            ParcelId = parcelId,
            Records = [merged]
        };
    }

    private static TitleResearchRecord CoerceRecord(TitleResearchRecord input)
    {
        return new TitleResearchRecord
        {
            Instrument = NormalizeText(input.Instrument),
            Book = NormalizeBookOrPageId(input.Book),
            Page = NormalizeBookOrPageId(input.Page),
            Reception = NormalizeId(input.Reception),
            DocumentDate = NormalizeDateIso(input.DocumentDate),
            FilingDate = NormalizeDateIso(input.FilingDate),
            Grantor = NormalizeText(input.Grantor),
            Grantee = NormalizeText(input.Grantee),
            LegalDescription = NormalizeLegalOutputCompact(input.LegalDescription),
            Comments = NormalizeText(input.Comments),
            FieldBoundingBoxes = null
        };
    }

    private static Dictionary<string, TitleResearchBoundingBox?> CoerceFieldBoundingBoxes(TitleResearchRecord record, int pageOffset)
    {
        var fieldBoundingBoxes = new Dictionary<string, TitleResearchBoundingBox?>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in BoundingBoxFields)
        {
            TitleResearchBoundingBox? rawBox = null;
            if (record.FieldBoundingBoxes is not null && record.FieldBoundingBoxes.TryGetValue(field, out var existing))
            {
                rawBox = existing;
            }

            fieldBoundingBoxes[field] = CoerceBox(rawBox, pageOffset);
        }

        return fieldBoundingBoxes;
    }

    private static TitleResearchBoundingBox? CoerceBox(TitleResearchBoundingBox? rawBox, int pageOffset)
    {
        if (rawBox is null)
        {
            return null;
        }

        var page = ParseBoxPage(rawBox);
        if (page is null)
        {
            return null;
        }

        var xywh = ExtractBoxXywh(rawBox, allowCorners: true);
        if (xywh is null)
        {
            return null;
        }

        var (x, y, width, height) = xywh.Value;
        var corners = ExtractCorners(rawBox, x, y, width, height);
        return BuildBox(page.Value + pageOffset, x, y, width, height, corners.X1, corners.Y1, corners.X2, corners.Y2);
    }

    private static TitleResearchRecord MergeRecordCandidates(List<Candidate> candidates)
    {
        var fieldBboxes = new Dictionary<string, TitleResearchBoundingBox?>(StringComparer.OrdinalIgnoreCase);

        var (book, bookBox) = SelectLatestNonNullWithBoundingBox("book", candidates);
        var (page, pageBox) = SelectLatestNonNullWithBoundingBox("page", candidates);
        var (reception, _) = SelectLatestNonNullWithBoundingBox("reception", candidates);
        var (filingDate, filingDateBox) = SelectLatestNonNullWithBoundingBox("filing_date", candidates);
        var (documentDate, documentDateBox) = SelectEarliestNonNullWithBoundingBox("document_date", candidates);

        var (instrument, instrumentBox) = SelectMajorityTextWithBoundingBox("instrument", candidates);
        var (grantor, grantorBox) = SelectLongestTextWithBoundingBox("grantor", candidates);
        var (grantee, granteeBox) = SelectLongestTextWithBoundingBox("grantee", candidates);
        var (legalDescription, legalDescriptionBox) = SelectLongestTextWithBoundingBox("legal_description", candidates);
        var comments = MergeComments(candidates);

        SetFieldBoundingBox(fieldBboxes, "instrument", instrument, instrumentBox, candidates);
        SetFieldBoundingBox(fieldBboxes, "book", book, bookBox, candidates);
        SetFieldBoundingBox(fieldBboxes, "page", page, pageBox, candidates);
        SetFieldBoundingBox(fieldBboxes, "document_date", documentDate, documentDateBox, candidates);
        SetFieldBoundingBox(fieldBboxes, "filing_date", filingDate, filingDateBox, candidates);
        SetFieldBoundingBox(fieldBboxes, "grantor", grantor, grantorBox, candidates);
        SetFieldBoundingBox(fieldBboxes, "grantee", grantee, granteeBox, candidates);
        SetFieldBoundingBox(fieldBboxes, "legal_description", legalDescription, legalDescriptionBox, candidates);

        return new TitleResearchRecord
        {
            Instrument = instrument,
            Book = book,
            Page = page,
            Reception = reception,
            DocumentDate = documentDate,
            FilingDate = filingDate,
            Grantor = grantor,
            Grantee = grantee,
            LegalDescription = legalDescription,
            Comments = comments,
            FieldBoundingBoxes = fieldBboxes
        };
    }

    private static (string? Value, TitleResearchBoundingBox? BoundingBox) SelectLatestNonNullWithBoundingBox(
        string field,
        List<Candidate> candidates) =>
        SelectNonNullWithBoundingBox(field, candidates, item => (item.ChunkIndex, item.Value.Length), reverse: true);

    private static (string? Value, TitleResearchBoundingBox? BoundingBox) SelectEarliestNonNullWithBoundingBox(
        string field,
        List<Candidate> candidates) =>
        SelectNonNullWithBoundingBox(field, candidates, item => (item.ChunkIndex, -item.Value.Length), reverse: false);

    private static (string? Value, TitleResearchBoundingBox? BoundingBox) SelectMajorityTextWithBoundingBox(
        string field,
        List<Candidate> candidates)
    {
        var keyed = new List<(string Key, string Value, TitleResearchBoundingBox? Box)>();
        foreach (var candidate in candidates)
        {
            var value = GetFieldValue(candidate.Record, field);
            var normalized = NormalizeText(value);
            if (normalized is null)
            {
                continue;
            }

            keyed.Add((normalized.ToLowerInvariant(), normalized, GetFieldBox(candidate.FieldBoundingBoxes, field)));
        }

        if (keyed.Count == 0)
        {
            return (null, null);
        }

        var winnerKey = keyed
            .GroupBy(item => item.Key)
            .OrderByDescending(group => group.Count())
            .ThenByDescending(group => group.Key.Length)
            .First()
            .Key;

        var winner = keyed.First(item => item.Key == winnerKey);
        return (winner.Value, CopyBox(winner.Box));
    }

    private static (string? Value, TitleResearchBoundingBox? BoundingBox) SelectLongestTextWithBoundingBox(
        string field,
        List<Candidate> candidates) =>
        SelectNonNullWithBoundingBox(field, candidates, item => item.Value.Length, reverse: true);

    private static string? MergeComments(List<Candidate> candidates)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var parts = new List<string>();

        foreach (var candidate in candidates)
        {
            var normalized = NormalizeText(candidate.Record.Comments);
            if (normalized is null || !seen.Add(normalized))
            {
                continue;
            }

            parts.Add(normalized);
        }

        return parts.Count == 0 ? null : string.Join(" | ", parts);
    }

    private static TitleResearchBoundingBox? FallbackBoundingBoxForValue(string field, string value, List<Candidate> candidates)
    {
        var matches = new List<(int ChunkIndex, TitleResearchBoundingBox Box)>();
        foreach (var candidate in candidates)
        {
            if (GetFieldValue(candidate.Record, field) != value)
            {
                continue;
            }

            var box = GetFieldBox(candidate.FieldBoundingBoxes, field);
            if (box is not null)
            {
                matches.Add((candidate.ChunkIndex, box));
            }
        }

        if (matches.Count == 0)
        {
            return null;
        }

        if (field is "book" or "page" or "filing_date")
        {
            matches = matches.OrderByDescending(item => item.ChunkIndex).ToList();
        }
        else if (field == "document_date")
        {
            matches = matches.OrderBy(item => item.ChunkIndex).ToList();
        }

        return CopyBox(matches[0].Box);
    }

    private static void SetFieldBoundingBox(
        Dictionary<string, TitleResearchBoundingBox?> fieldBboxes,
        string field,
        string? value,
        TitleResearchBoundingBox? selectedBox,
        List<Candidate> candidates)
    {
        fieldBboxes[field] = value is null
            ? null
            : selectedBox ?? FallbackBoundingBoxForValue(field, value, candidates);
    }

    private static (string? Value, TitleResearchBoundingBox? BoundingBox) SelectNonNullWithBoundingBox<TSort>(
        string field,
        List<Candidate> candidates,
        Func<FieldValueCandidate, TSort> keySelector,
        bool reverse)
    {
        var values = CollectNonNullFieldValues(field, candidates);
        return PickValueWithBoundingBox(values, keySelector, reverse);
    }

    private static List<FieldValueCandidate> CollectNonNullFieldValues(string field, List<Candidate> candidates)
    {
        var values = new List<FieldValueCandidate>();
        foreach (var candidate in candidates)
        {
            var value = GetFieldValue(candidate.Record, field);
            if (value is null)
            {
                continue;
            }

            values.Add(new FieldValueCandidate(
                candidate.ChunkIndex,
                value,
                GetFieldBox(candidate.FieldBoundingBoxes, field)));
        }

        return values;
    }

    private static (string? Value, TitleResearchBoundingBox? BoundingBox) PickValueWithBoundingBox<TSort>(
        List<FieldValueCandidate> values,
        Func<FieldValueCandidate, TSort> keySelector,
        bool reverse)
    {
        if (values.Count == 0)
        {
            return (null, null);
        }

        var sorted = reverse
            ? values.OrderByDescending(keySelector).ToList()
            : values.OrderBy(keySelector).ToList();

        return (sorted[0].Value, CopyBox(sorted[0].BoundingBox));
    }

    private static string? GetFieldValue(TitleResearchRecord record, string field) =>
        field switch
        {
            "instrument" => record.Instrument,
            "book" => record.Book,
            "page" => record.Page,
            "reception" => record.Reception,
            "document_date" => record.DocumentDate,
            "filing_date" => record.FilingDate,
            "grantor" => record.Grantor,
            "grantee" => record.Grantee,
            "legal_description" => record.LegalDescription,
            "comments" => record.Comments,
            _ => null
        };

    private static TitleResearchBoundingBox? GetFieldBox(Dictionary<string, TitleResearchBoundingBox?> fieldBboxes, string field)
    {
        if (!fieldBboxes.TryGetValue(field, out var box))
        {
            return null;
        }

        return CopyBox(box);
    }

    private static TitleResearchBoundingBox? CopyBox(TitleResearchBoundingBox? box)
    {
        if (box is null)
        {
            return null;
        }

        var page = ParseBoxPage(box);
        if (page is null)
        {
            return null;
        }

        var xywh = ExtractBoxXywh(box, allowCorners: false);
        if (xywh is null)
        {
            return null;
        }

        var (x, y, width, height) = xywh.Value;
        var corners = ExtractCorners(box, x, y, width, height);
        return BuildBox(page.Value, x, y, width, height, corners.X1, corners.Y1, corners.X2, corners.Y2);
    }

    private static int? ParseBoxPage(TitleResearchBoundingBox rawBox)
    {
        if (rawBox.Page < 1)
        {
            return null;
        }

        return rawBox.Page;
    }

    private static (double X, double Y, double Width, double Height)? ExtractBoxXywh(TitleResearchBoundingBox rawBox, bool allowCorners)
    {
        var x = rawBox.X;
        var y = rawBox.Y;
        var width = rawBox.Width;
        var height = rawBox.Height;

        if (allowCorners && (width <= 0 || height <= 0))
        {
            var corner = ExtractCornerBoxXywh(rawBox);
            if (corner is not null)
            {
                (x, y, width, height) = corner.Value;
            }
        }

        if (width <= 0 || height <= 0)
        {
            return null;
        }

        return (x, y, width, height);
    }

    private static (double X, double Y, double Width, double Height)? ExtractCornerBoxXywh(TitleResearchBoundingBox rawBox)
    {
        if (rawBox.X1 is null || rawBox.Y1 is null || rawBox.X2 is null || rawBox.Y2 is null)
        {
            return null;
        }

        var x = Math.Min(rawBox.X1.Value, rawBox.X2.Value);
        var y = Math.Min(rawBox.Y1.Value, rawBox.Y2.Value);
        var width = Math.Abs(rawBox.X2.Value - rawBox.X1.Value);
        var height = Math.Abs(rawBox.Y2.Value - rawBox.Y1.Value);

        if (width <= 0 || height <= 0)
        {
            return null;
        }

        return (x, y, width, height);
    }

    private static (double X1, double Y1, double X2, double Y2) ExtractCorners(
        TitleResearchBoundingBox rawBox,
        double x,
        double y,
        double width,
        double height)
    {
        if (rawBox.X1 is not null && rawBox.Y1 is not null && rawBox.X2 is not null && rawBox.Y2 is not null)
        {
            return (
                Math.Min(rawBox.X1.Value, rawBox.X2.Value),
                Math.Min(rawBox.Y1.Value, rawBox.Y2.Value),
                Math.Max(rawBox.X1.Value, rawBox.X2.Value),
                Math.Max(rawBox.Y1.Value, rawBox.Y2.Value));
        }

        return (x, y, x + width, y + height);
    }

    private static TitleResearchBoundingBox BuildBox(
        int page,
        double x,
        double y,
        double width,
        double height,
        double x1,
        double y1,
        double x2,
        double y2)
    {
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

    private static string? NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var cleaned = Regex.Replace(value.Trim(), @"\s+", " ");
        if (EmptyTokens.Contains(cleaned))
        {
            return null;
        }

        return cleaned.Trim(' ', '\t', '\r', '\n', '"', '\'');
    }

    private static string? NormalizeId(string? value)
    {
        var text = NormalizeText(value);
        if (text is null)
        {
            return null;
        }

        var compact = Regex.Replace(text, @"[,\s]", "");
        if (string.IsNullOrWhiteSpace(compact))
        {
            return null;
        }

        if (Regex.IsMatch(compact, @"^\d+(?:\.0+)?$") && decimal.TryParse(compact, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return decimal.Truncate(number).ToString(CultureInfo.InvariantCulture);
        }

        return compact.ToUpperInvariant();
    }

    private static string? NormalizeBookOrPageId(string? value)
    {
        var normalized = NormalizeId(value);
        if (normalized is null || normalized.All(char.IsDigit) || !normalized.Any(char.IsLetter))
        {
            return normalized;
        }

        var numericSegments = Regex.Matches(normalized, @"\d+(?:\.\d+)?");
        if (numericSegments.Count != 1)
        {
            return normalized;
        }

        var candidate = numericSegments[0].Value;
        if (!decimal.TryParse(candidate, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
        {
            return normalized;
        }

        return decimal.Truncate(number).ToString(CultureInfo.InvariantCulture);
    }

    private static string? NormalizeDateIso(string? value)
    {
        var text = NormalizeText(value);
        if (text is null)
        {
            return null;
        }

        foreach (var format in DateFormats)
        {
            if (DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            {
                return parsed.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
        }

        if (DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var fallback))
        {
            return fallback.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        return null;
    }

    private static string? NormalizeLegalOutputCompact(string? value)
    {
        var text = NormalizeText(value);
        if (text is null)
        {
            return null;
        }

        var output = text;
        foreach (var (pattern, replacement) in LegalDescriptionPhraseReplacements)
        {
            output = Regex.Replace(output, pattern, replacement, RegexOptions.IgnoreCase);
        }

        foreach (var (pattern, evaluator) in LegalDescriptionPatternEvaluators)
        {
            output = Regex.Replace(output, pattern, evaluator, RegexOptions.IgnoreCase);
        }

        return Regex.Replace(output, @"\s+", " ").Trim();
    }

    private sealed record Candidate(
        int ChunkIndex,
        TitleResearchRecord Record,
        Dictionary<string, TitleResearchBoundingBox?> FieldBoundingBoxes);

    private sealed record FieldValueCandidate(
        int ChunkIndex,
        string Value,
        TitleResearchBoundingBox? BoundingBox);
}
