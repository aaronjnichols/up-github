using System.Text.Json;
using System.Text.Json.Serialization;
using UnifiedPlatform.Common.Services.TextExtraction;

Console.WriteLine("Running Text Extraction...");

var textExtractor = new TextExtractor();

var response = await textExtractor.ExtractText<TitleResearchResponse>(new TextExtractionOptions
{
    Url = "http://10.55.36.58:1234/v1",
    ApiKey = "not-needed",
    ModelId = "qwen/qwen3.5-35b-a3b",
    SystemPrompt = """
    # Role
    You are an expert Title Research Agent. Extract structured real estate data from scanned historical documents (deeds, leases, easements) with high precision for chain-of-title analysis.

    # Workflow
    1. Consolidate information across all pages belonging to the same document.
    2. Process documents by their recording identifiers when possible.
    3. Prefer recording stamps/seals for Book, Page, Filing Date, and Time.

    # Extraction Priorities
    1. Instrument
    2. Book
    3. Page
    4. Document Date
    5. Filing Date
    6. Grantor
    7. Grantee
    8. Legal Description
    9. Comments

    # Legal Description Guidance
    - Capture full section/township/range content, but output `legal_description` in compact runsheet notation instead of verbose deed prose.
    - Prefer this pattern when parseable: `T{township}{N|S}-R{range}{E|W}, Section {section}: <tract list>`.
    - Use digits for numbers and compact tract tokens (`SENW`, `NESW`, `SWNE`, `NWSE`, `E2SW`, `W2SE`).
    - Do not emit fractional tract notation (`SE1/4 NW1/4`, `E1/2 SW1/4`, etc.); normalize those forms to compact tokens before returning JSON.
    - Preserve parcel distinctions if multiple parcels are present.

    # Comments Guidance
    - Include relevant "Subject to" clauses.
    - Include "Excepting and Reserving" clauses.
    - Include material caveats tied to title interpretation.

    # Quality Rules
    - Do not invent missing facts.
    - If a value is missing or unreadable, return null.
    - If handwriting is ambiguous, preserve best effort text and uncertainty in comments.

    Extract the recording and legal data from the provided land record document images.


    Legal description output format (required):
    - Return `legal_description` in compact runsheet notation, not full deed prose.
    - Use this structure whenever parseable: `T{township}{N|S}-R{range}{E|W}, Section {section}: <tract list>`.
    - Use digits for numbers (`Section 6`, `Lots 2-3`), never spelled-out numbers.
    - Use compact tract shorthand only. Do not output fractional forms like `SE1/4 NW1/4`, `NE1/4 SW1/4`, `E1/2 SW1/4`, `W1/2 SE1/4`.
    - Convert long-form aliquot text to shorthand tokens:
      - `Southeast Quarter of the Northwest Quarter` -> `SENW`
      - `Northeast Quarter of the Southwest Quarter` -> `NESW`
      - `Southwest Quarter of the Northeast Quarter` -> `SWNE`
      - `Northwest Quarter of the Southeast Quarter` -> `NWSE`
      - `East Half of the Southwest Quarter` -> `E2SW`
      - `West Half of the Southeast Quarter` -> `W2SE`
    - Also convert equivalent fractional shorthand to the same compact tokens:
      - `SE1/4 NW1/4` -> `SENW`
      - `NE1/4 SW1/4` -> `NESW`
      - `SW1/4 NE1/4` -> `SWNE`
      - `NW1/4 SE1/4` -> `NWSE`
      - `E1/2 SW1/4` -> `E2SW`
      - `W1/2 SE1/4` -> `W2SE`
    - Convert lot wording like `Lot Two (2) and Three (3)` to `Lots 2-3`.
    - If multiple township/range/section blocks are present, include each block in order using the same compact style.
    - Omit non-essential legal boilerplate (for example, meridian/county/state trailing prose) unless needed to preserve tract meaning.
    - Final normalization check before returning JSON: if any `1/4` or `1/2` remains in `legal_description`, rewrite that tract to compact shorthand.

    Example output (format/style reference only; synthetic values):

    ```json
    {
      "schema_version": "1.0",
      "parcel_id": "1234-567-89-000",
      "records": [
        {
          "instrument": "Warranty Deed",
          "book": "412",
          "page": "98",
          "reception": "550123",
          "document_date": "1948-06-14",
          "filing_date": "1948-06-15",
          "grantor": "Henry L. Adams and Ruth Adams, husband and wife",
          "grantee": "Eleanor M. Brown",
          "legal_description": "T5N-R57W, Section 6: Lot 2, S2NE, SENW",
          "comments": "Subject to easement recorded in Book 390 Page 211"
        },
        {
          "instrument": "Release of Mortgage",
          "book": "478",
          "page": "12",
          "reception": "601998",
          "document_date": "1951-01-03",
          "filing_date": "1951-01-05",
          "grantor": "First Plains Bank",
          "grantee": "Eleanor M. Brown",
          "legal_description": null,
          "comments": null
        }
      ]
    }
    ```

    Rules:
    - Consolidate data across all pages belonging to the same recorded instrument.
    - One item in `records` per logical recorded document.
    - Use exact key names from the schema.
    - If a value is missing or unreadable, use `null`.
    - For `book` and `page`: strip any leading letter prefix and hyphens — output digits only. For example, `B-412`, `B412`, or `B 412` should all become `"412"`. Likewise `P-98`, `P98`, `P 98` should become `"98"`.
    - Do not OCR/derive `reception` from document body text; return `null` for `reception` when uncertain.
    - Normalize parseable dates to `YYYY-MM-DD`.
    - Do not invent values not present in the document.
    """,
    OutputJsonSchema = """
    {
        "$schema": "https://json-schema.org/draft/2020-12/schema",
        "title": "TextExtractionResponse",
        "type": "object",
        "properties": {
            "instrument": {
                "type": "string",
                "description": "Document type: Release of Mortgage, Warranty Deed, etc"
            },
            "book": {
                "type": "string",
                "description": "digits only, no letters or hyphens, e.g. \"412\" not \"B-412\" or \"B412\""
            },
            "page": {
                "type": "string",
                "description": "digits only, no letters or hyphens, e.g. \"98\" not \"P-98\" or \"P98\""
            },
            "reception": {
                "type": "string",
                "description": "file name"
            },
            "document_date": {
                "type": "string",
                "description": "YYYY-MM-DD"
            },
            "filing_date": {
                "type": "string",
                "description": "YYYY-MM-DD"
            },
            "grantor": {
                "type": "string",
                "description": "The Grantor"
            },
            "grantee": {
                "type": "string",
                "description": "The Grantee"
            },
            "legal_description": {
                "type": "string",
                "description": "The legal description"
            },
            "comments": {
                "type": "string",
                "description": "Additional notes or information"
            }
        },
        "required": [
        "summary",
        "date",
        "purpose"
        ],
        "additionalProperties": false
    }
    """,
    Image = File.ReadAllBytes(@"C:\temp\text-extractor\98840_page001.png")
});

Console.WriteLine(JsonSerializer.Serialize(response, new JsonSerializerOptions { WriteIndented = true }));

public record TitleResearchResponse
{
    [JsonPropertyName("instrument")]
    public string Instrument { get; set; }

    [JsonPropertyName("book")]
    public string Book { get; set; }

    [JsonPropertyName("page")]
    public string Page { get; set; }

    [JsonPropertyName("reception")]
    public string Reception { get; set; }

    [JsonPropertyName("document_date")]
    public string DocumentDate { get; set; }

    [JsonPropertyName("filing_date")]
    public string FilingDate { get; set; }

    [JsonPropertyName("grantor")]
    public string Grantor { get; set; }

    [JsonPropertyName("grantee")]
    public string Grantee { get; set; }

    [JsonPropertyName("legal_description")]
    public string LegalDescription { get; set; }

    [JsonPropertyName("comments")]
    public string Comments { get; set; }
}
