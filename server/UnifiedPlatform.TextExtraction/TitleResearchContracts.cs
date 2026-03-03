internal static class TitleResearchContracts
{
    public const string PromptsDirectoryName = "prompts";
    public const string DefaultSystemPromptFileName = "system_title_agent_json_with_bboxes.md";
    public const string DefaultTaskPromptFileName = "extract_runsheet_json_with_bboxes.md";

    public static string OutputJsonSchema =>
        """
        {
          "$schema": "https://json-schema.org/draft/2020-12/schema",
          "title": "TitleResearchExtractionResponse",
          "type": "object",
          "properties": {
            "schema_version": { "type": ["string", "null"] },
            "parcel_id": { "type": ["string", "null"] },
            "records": {
              "type": "array",
              "items": {
                "type": "object",
                "properties": {
                  "instrument": { "type": ["string", "null"] },
                  "book": { "type": ["string", "null"] },
                  "page": { "type": ["string", "null"] },
                  "reception": { "type": ["string", "null"] },
                  "document_date": { "type": ["string", "null"] },
                  "filing_date": { "type": ["string", "null"] },
                  "grantor": { "type": ["string", "null"] },
                  "grantee": { "type": ["string", "null"] },
                  "legal_description": { "type": ["string", "null"] },
                  "comments": { "type": ["string", "null"] },
                  "field_bboxes": {
                    "type": ["object", "null"],
                    "properties": {
                      "instrument": { "$ref": "#/$defs/bbox" },
                      "book": { "$ref": "#/$defs/bbox" },
                      "page": { "$ref": "#/$defs/bbox" },
                      "document_date": { "$ref": "#/$defs/bbox" },
                      "filing_date": { "$ref": "#/$defs/bbox" },
                      "grantor": { "$ref": "#/$defs/bbox" },
                      "grantee": { "$ref": "#/$defs/bbox" },
                      "legal_description": { "$ref": "#/$defs/bbox" }
                    },
                    "additionalProperties": false
                  }
                },
                "additionalProperties": false
              }
            }
          },
          "$defs": {
            "bbox": {
              "type": ["object", "null"],
              "properties": {
                "page": { "type": "integer", "minimum": 1 },
                "x": { "type": "number" },
                "y": { "type": "number" },
                "width": { "type": "number" },
                "height": { "type": "number" }
              },
              "required": ["page", "x", "y", "width", "height"],
              "additionalProperties": false
            }
          },
          "required": ["records"],
          "additionalProperties": false
        }
        """;
}
