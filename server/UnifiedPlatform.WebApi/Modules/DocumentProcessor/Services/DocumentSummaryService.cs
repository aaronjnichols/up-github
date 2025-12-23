using System.Text.Json;
using OpenAI.Chat;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services;

public interface IDocumentSummaryService
{
    Task<DocumentSummaryResponse> GetDocumentSummaryAsync(string prompt, IEnumerable<DocumentSearchResponse> documentSearchResponses, CancellationToken cancellationToken = default);
}

public class DocumentSummaryService : IDocumentSummaryService
{
    private readonly IConfigurationService _configurationService;

    public DocumentSummaryService(IConfigurationService configurationService)
    {
        _configurationService = configurationService;
    }

    public async Task<DocumentSummaryResponse> GetDocumentSummaryAsync(string prompt, IEnumerable<DocumentSearchResponse> documentSearchResponses, CancellationToken cancellationToken = default)
    {
        var client = new ChatClient(
            model: _configurationService.OpenAIConfig.ChatModel,
            credential: new System.ClientModel.ApiKeyCredential(string.IsNullOrWhiteSpace(_configurationService.OpenAIConfig.ApiKey) ? "not-needed" : _configurationService.OpenAIConfig.ApiKey),
            options: new OpenAI.OpenAIClientOptions
            {
                Endpoint = new Uri(_configurationService.OpenAIConfig.ChatEndpointUrl)
            }
        );

        var responseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
            jsonSchemaFormatName: "summary_text_response",
            jsonSchema: BinaryData.FromString("""
                {
                    "$schema": "https://json-schema.org/draft/2020-12/schema",
                    "title": "SummaryAndTextResponse",
                    "type": "object",
                    "properties": {
                        "answer": {
                            "type": "string",
                            "description": "The answer to the user's prompt using the context provided"
                        },
                        "chunks_used": {
                            "type": "array",
                            "description": "The list of document chunks used to generate the answer",
                            "items": {
                                "type": "object",
                                "properties": {
                                    "document_id": {
                                        "type": "integer",
                                        "description": "The ID of the document"
                                    },
                                    "chunk_id": {
                                        "type": "integer",
                                        "description": "The ID of the chunk within the document"
                                    },
                                    "file_name": {
                                        "type": "string",
                                        "description": "The name of the file"
                                    },
                                    "file_url": {
                                        "type": "string",
                                        "description": "The URL of the file"
                                    },
                                    "page_number": {
                                        "type": ["integer", "null"],
                                        "description": "The page number of the chunk, if applicable"
                                    }
                                },
                                "required": ["document_id", "chunk_id", "file_name", "file_url", "page_number"]
                            }
                        }
                    },
                    "required": [
                        "answer",
                        "chunks_used"
                    ],
                    "additionalProperties": false
                }
                """),
            jsonSchemaIsStrict: true
        );

        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var context = JsonSerializer.Serialize(documentSearchResponses, options);

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage("""
                You are a helpful assistant that answers questions based on the provided document chunks.
                ONLY USE THE DATA PROVIDED in the JSON context.
                The context is an array of objects, each having a `content` field and a `chunkId`.
                When you use information from a chunk, you MUST include that chunk's details in the `chunks_used` array of your response.
                Match the `chunkId` from the input to the `chunk_id` in your response.
                Do not include citation information (like [1] or ChunkId) in the `answer` text itself.
                If the answer is not in the provided context, respond with "Sorry, we were unable to find an answer to your question".
                """),
            new SystemChatMessage($"Context data: {context}"),
            new UserChatMessage(new ChatMessageContentPart[]
            {
                ChatMessageContentPart.CreateTextPart(prompt)
            })
        };

        ChatCompletion response = await client.CompleteChatAsync(messages, new ChatCompletionOptions { ResponseFormat = responseFormat }, cancellationToken);

        var summary = response.Content.FirstOrDefault()?.Text;

        if (string.IsNullOrWhiteSpace(summary))
        {
            return new DocumentSummaryResponse { Answer = string.Empty };
        }

        return JsonSerializer.Deserialize<DocumentSummaryResponse>(summary) ?? new DocumentSummaryResponse { Answer = string.Empty };
    }
}
