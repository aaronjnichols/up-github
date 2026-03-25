using System.Text.Json;
using System.Text.Json.Serialization;
using OpenAI.Chat;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services;

public interface IDueDiligenceChatService
{
    Task<DueDiligenceChatResponse> ChatAsync(
        DueDiligenceChatRequest request,
        JsonElement? analysisResults,
        CancellationToken cancellationToken = default);
}

public class DueDiligenceChatService(IConfigurationService configurationService) : IDueDiligenceChatService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    public async Task<DueDiligenceChatResponse> ChatAsync(
        DueDiligenceChatRequest request,
        JsonElement? analysisResults,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.LatestUserMessage))
        {
            throw new ArgumentException("A user message is required.", nameof(request));
        }

        var normalizedConversation = NormalizeConversation(request.RecentConversation);

        if (analysisResults is null)
        {
            return CreateResponse(
                request,
                normalizedConversation,
                "Analysis results are not available for this request yet, so I can't answer questions about the site just yet.");
        }

        if (string.IsNullOrWhiteSpace(configurationService.OpenAIConfig.ChatModel)
            || string.IsNullOrWhiteSpace(configurationService.OpenAIConfig.ChatEndpointUrl))
        {
            return CreateResponse(
                request,
                normalizedConversation,
                "Chat is not configured for due diligence analysis yet, so I can't answer questions from the analysis results right now.");
        }

        var responseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
            jsonSchemaFormatName: "due_diligence_chat_response",
            jsonSchema: BinaryData.FromString("""
                {
                    "$schema": "https://json-schema.org/draft/2020-12/schema",
                    "title": "DueDiligenceChatResponse",
                    "type": "object",
                    "properties": {
                        "answer": {
                            "type": "string"
                        },
                        "used_sections": {
                            "type": "array",
                            "items": {
                                "type": "string"
                            }
                        }
                    },
                    "required": ["answer", "used_sections"],
                    "additionalProperties": false
                }
                """),
            jsonSchemaIsStrict: true);

        var conversationJson = JsonSerializer.Serialize(normalizedConversation, JsonOptions);
        var analysisJson = analysisResults.Value.GetRawText();

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage("""
                You answer questions about a due diligence site review using only the provided JSON from analysis_results.json.
                Only use facts that are explicitly present in the JSON context.
                If the answer is not available in the JSON, say so plainly and do not guess.
                Keep the tone concise, practical, and grounded in the site-analysis context.
                Return the names of the top-level JSON sections you used in the `used_sections` array.
                """),
            new SystemChatMessage($"analysis_results.json: {analysisJson}"),
            new SystemChatMessage($"recent_conversation: {conversationJson}"),
            new UserChatMessage(request.LatestUserMessage.Trim())
        };

        try
        {
            var client = new ChatClient(
                model: configurationService.OpenAIConfig.ChatModel,
                credential: new System.ClientModel.ApiKeyCredential(string.IsNullOrWhiteSpace(configurationService.OpenAIConfig.ApiKey) ? "not-needed" : configurationService.OpenAIConfig.ApiKey),
                options: new OpenAI.OpenAIClientOptions
                {
                    Endpoint = new Uri(configurationService.OpenAIConfig.ChatEndpointUrl)
                });

            var completion = await client.CompleteChatAsync(
                messages,
                new ChatCompletionOptions { ResponseFormat = responseFormat },
                cancellationToken);

            var payload = completion.Value.Content.FirstOrDefault()?.Text;
            if (string.IsNullOrWhiteSpace(payload))
            {
                return CreateResponse(
                    request,
                    normalizedConversation,
                    "I couldn't generate a grounded answer from the available analysis results.");
            }

            var parsedResponse = JsonSerializer.Deserialize<StructuredChatResponse>(payload, JsonOptions) ?? new StructuredChatResponse();

            return new DueDiligenceChatResponse
            {
                LatestUserMessage = request.LatestUserMessage,
                RecentConversation = normalizedConversation,
                Answer = string.IsNullOrWhiteSpace(parsedResponse.Answer)
                    ? "I couldn't find a grounded answer to that question in the analysis results."
                    : parsedResponse.Answer,
                UsedSections = parsedResponse.UsedSections
                    .Where(section => !string.IsNullOrWhiteSpace(section))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray()
            };
        }
        catch
        {
            return CreateResponse(
                request,
                normalizedConversation,
                "I couldn't generate a grounded answer from the available analysis results right now.");
        }
    }

    private static DueDiligenceChatTurn[] NormalizeConversation(IEnumerable<DueDiligenceChatTurn>? turns)
        => turns?
            .Where(turn => !string.IsNullOrWhiteSpace(turn.Message))
            .TakeLast(8)
            .Select(turn => new DueDiligenceChatTurn
            {
                Role = NormalizeRole(turn.Role),
                Message = turn.Message.Trim()
            })
            .ToArray() ?? [];

    private static string NormalizeRole(string? role)
        => string.Equals(role, "assistant", StringComparison.OrdinalIgnoreCase) ? "assistant" : "user";

    private static DueDiligenceChatResponse CreateResponse(
        DueDiligenceChatRequest request,
        DueDiligenceChatTurn[] normalizedConversation,
        string answer)
        => new()
        {
            LatestUserMessage = request.LatestUserMessage,
            RecentConversation = normalizedConversation,
            Answer = answer,
            UsedSections = []
        };

    private sealed class StructuredChatResponse
    {
        [JsonPropertyName("answer")]
        public string Answer { get; set; } = string.Empty;

        [JsonPropertyName("used_sections")]
        public string[] UsedSections { get; set; } = [];
    }
}
