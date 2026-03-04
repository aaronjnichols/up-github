public static class TitleResearchSampleTransformer
{
    public static TitleResearchExtractionResponse ApplyReceptionFromSampleId(
        TitleResearchExtractionResponse payload,
        string sampleId)
    {
        if (!SampleIdUtilities.TryGetNumericReception(sampleId, out var reception))
        {
            return payload;
        }

        return payload with
        {
            Records = payload.Records
                .Select(record => record with { Reception = reception })
                .ToList()
        };
    }
}
