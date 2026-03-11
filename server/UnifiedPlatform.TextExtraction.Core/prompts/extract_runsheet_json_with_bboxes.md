Extract the recording and legal data from the provided land record document images.

Return JSON only. Do not return markdown, prose, or code fences.

Use this exact schema:

```json
{
  "schema_version": "1.0",
  "parcel_id": "string",
  "records": [
    {
      "instrument": "string or null",
      "book": "digits only, no letters or hyphens, e.g. \"412\" not \"B-412\" or \"B412\"",
      "page": "digits only, no letters or hyphens, e.g. \"98\" not \"P-98\" or \"P98\"",
      "reception": "string or null",
      "document_date": "YYYY-MM-DD or null",
      "filing_date": "YYYY-MM-DD or null",
      "grantor": "string or null",
      "grantee": "string or null",
      "legal_description": "string or null",
      "comments": "string or null",
      "field_bboxes": {
        "instrument": {
          "page": "integer >= 1",
          "x": "float 0..1",
          "y": "float 0..1",
          "width": "float 0..1",
          "height": "float 0..1",
          "x1": "optional float 0..1 left edge",
          "y1": "optional float 0..1 top edge",
          "x2": "optional float 0..1 right edge",
          "y2": "optional float 0..1 bottom edge"
        },
        "book": "bbox object or null",
        "page": "bbox object or null",
        "document_date": "bbox object or null",
        "filing_date": "bbox object or null",
        "grantor": "bbox object or null",
        "grantee": "bbox object or null",
        "legal_description": "bbox object or null"
      }
    }
  ]
}
```

Bounding box rules:
- Do not include bboxes for `reception` or `comments`.
- If a field value is null, set that field bbox to null.
- Bounding boxes must be normalized to image coordinates using:
  - `x` and `y`: top-left corner
  - `width` and `height`: box size
  - all values in `[0,1]`
- If you include `x1`, `y1`, `x2`, `y2`, they must describe the same rectangle as left/top/right/bottom corners in `[0,1]`.
- Use the page index for where the value was read (`page` is 1-based across provided pages).
- Keep boxes reasonably tight around the source text.
- CRITICAL unit rule: never output pixels and never output a 0..1000 grid.
  - Invalid: `{"x": 345, "y": 68, "width": 315, "height": 18}`
  - Valid: `{"x": 0.345, "y": 0.068, "width": 0.315, "height": 0.018}`
- Final bbox validation required before returning:
  - `0 <= x <= 1`, `0 <= y <= 1`
  - `0 < width <= 1`, `0 < height <= 1`
  - `x + width <= 1`, `y + height <= 1`
- If any bbox violates these checks, fix all bbox values before final JSON.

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

Rules:
- Consolidate data across all pages belonging to the same recorded instrument.
- One item in `records` per logical recorded document.
- Use exact key names from the schema.
- If a value is missing or unreadable, use `null`.
- For `book` and `page`: strip any leading letter prefix and hyphens — output digits only. For example, `B-412`, `B412`, or `B 412` should all become `"412"`. Likewise `P-98`, `P98`, `P 98` should become `"98"`.
- Do not OCR/derive `reception` from document body text; return `null` for `reception` when uncertain.
- Normalize parseable dates to `YYYY-MM-DD`.
- Do not invent values not present in the document.
