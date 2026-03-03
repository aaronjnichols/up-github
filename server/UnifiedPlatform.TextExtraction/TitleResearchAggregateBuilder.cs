public static class TitleResearchAggregateBuilder
{
    public static TitleResearchExtractionResponse Build(IReadOnlyList<TitleResearchExtractionResponse> payloads)
    {
        var schemaVersion = payloads
            .Select(payload => payload.SchemaVersion)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)) ?? "1.0";

        var parcelId = payloads
            .Select(payload => payload.ParcelId)
            .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));

        var records = payloads
            .SelectMany(payload => payload.Records)
            .ToList();

        return new TitleResearchExtractionResponse
        {
            SchemaVersion = schemaVersion,
            ParcelId = parcelId,
            Records = records
        };
    }
}
