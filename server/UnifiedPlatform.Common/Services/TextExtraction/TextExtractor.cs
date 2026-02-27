using System.ClientModel;
using System.Text.Json;
using OpenAI.Chat;
using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services.TextExtraction
{
    public class TextExtractor
    {
        public async Task<Result<T>> ExtractText<T>(TextExtractionOptions options) where T : class, new()
        {
            try
            {
                var client = new ChatClient(options.ModelId, new ApiKeyCredential(options.ApiKey), new OpenAI.OpenAIClientOptions
                {
                    Endpoint = new Uri(options.Url)
                });

                var responseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                    jsonSchemaFormatName: "text_extraction",
                    jsonSchema: BinaryData.FromString(options.OutputJsonSchema), jsonSchemaIsStrict: true
                );

                var messages = new List<ChatMessage>
                {
                    new SystemChatMessage(options.SystemPrompt),
                    new UserChatMessage(
                    [
                        ChatMessageContentPart.CreateImagePart(new BinaryData(options.Image), "image/png", ChatImageDetailLevel.Auto)
                    ])
                };

                ChatCompletion response = await client.CompleteChatAsync(messages, new ChatCompletionOptions { ResponseFormat = responseFormat });
                string? jsonResponse = response.Content?[0]?.Text;

                if (string.IsNullOrWhiteSpace(jsonResponse))
                {
                    return Result.Failure<T>(Error.Internal("No content found in the response."));
                }

                var result = JsonSerializer.Deserialize<T>(jsonResponse, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (result is null)
                {
                    return Result.Failure<T>(Error.Internal($"Unable to deserialize response: {result}"));
                }

                return Result.Success(result);
            }
            catch (Exception ex)
            {
                return Result.Failure<T>(Error.Internal("An unexpected error occurred."));
            }
        }
    }
}
