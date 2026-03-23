using System.ClientModel;
using System.Text.Json;
using OpenAI.Chat;
using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services.TextExtraction
{
    public class TextExtractor : ITextExtractor
    {
        public async Task<Result<T>> ExtractText<T>(TextExtractionOptions options) where T : class, new()
        {
            var response = await ExtractTextWithMetadata<T>(options);
            return response.IsFailure
                ? Result.Failure<T>(response.Error)
                : Result.Success(response.Value.Parsed);
        }

        public async Task<Result<TextExtractionResult<T>>> ExtractTextWithMetadata<T>(TextExtractionOptions options) where T : class, new()
        {
            try
            {
                var images = options.GetImages();
                if (images.Count == 0)
                {
                    return Result.Failure<TextExtractionResult<T>>(Error.Validation("At least one image is required for text extraction."));
                }

                var client = new ChatClient(options.ModelId, new ApiKeyCredential(options.ApiKey), new OpenAI.OpenAIClientOptions
                {
                    Endpoint = new Uri(options.Url),
                    NetworkTimeout = TimeSpan.FromSeconds(Math.Max(1, options.RequestTimeoutSeconds))
                });

                var responseFormat = ChatResponseFormat.CreateJsonSchemaFormat(
                    jsonSchemaFormatName: "text_extraction",
                    jsonSchema: BinaryData.FromString(options.OutputJsonSchema), jsonSchemaIsStrict: true
                );

                var userContent = new List<ChatMessageContentPart>();
                if (!string.IsNullOrWhiteSpace(options.UserPrompt))
                {
                    userContent.Add(ChatMessageContentPart.CreateTextPart(options.UserPrompt));
                }

                userContent.AddRange(images.Select(image =>
                    ChatMessageContentPart.CreateImagePart(new BinaryData(image.Data), image.MediaType, ChatImageDetailLevel.Auto)));

                var messages = new List<ChatMessage>
                {
                    new SystemChatMessage(options.SystemPrompt),
                    new UserChatMessage(userContent)
                };

                ChatCompletion response = await client.CompleteChatAsync(messages, new ChatCompletionOptions { ResponseFormat = responseFormat });
                string? jsonResponse = response.Content?[0]?.Text;

                if (string.IsNullOrWhiteSpace(jsonResponse))
                {
                    return Result.Failure<TextExtractionResult<T>>(new Error("parse_error", "No content found in the response."));
                }

                var result = JsonSerializer.Deserialize<T>(jsonResponse, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (result is null)
                {
                    return Result.Failure<TextExtractionResult<T>>(new Error("parse_error", $"Unable to deserialize response: {result}"));
                }

                return Result.Success(new TextExtractionResult<T>(result, jsonResponse));
            }
            catch (JsonException ex)
            {
                return Result.Failure<TextExtractionResult<T>>(new Error("parse_error", $"Unable to parse model response: {FormatException(ex)}"));
            }
            catch (TaskCanceledException ex)
            {
                return Result.Failure<TextExtractionResult<T>>(new Error("network_error", $"Request timed out or was canceled: {FormatException(ex)}"));
            }
            catch (HttpRequestException ex)
            {
                return Result.Failure<TextExtractionResult<T>>(new Error("network_error", $"Network error during text extraction: {FormatException(ex)}"));
            }
            catch (ClientResultException ex)
            {
                var code = ex.Status switch
                {
                    413 => "input_too_large",
                    >= 500 => "provider_error",
                    _ => IsInputTooLargeMessage(ex.Message) ? "input_too_large" : "provider_error"
                };
                return Result.Failure<TextExtractionResult<T>>(new Error(code, $"Provider error during text extraction (status {ex.Status}): {FormatException(ex)}"));
            }
            catch (Exception ex)
            {
                var code = IsInputTooLargeMessage(ex.Message) ? "input_too_large" : "client_error";
                return Result.Failure<TextExtractionResult<T>>(new Error(code, $"Unexpected error during text extraction: {FormatException(ex)}"));
            }
        }

        private static string FormatException(Exception ex)
        {
            var messages = new List<string> { $"{ex.GetType().Name}: {ex.Message}" };
            var current = ex.InnerException;
            var depth = 0;

            while (current is not null && depth < 3)
            {
                messages.Add($"{current.GetType().Name}: {current.Message}");
                current = current.InnerException;
                depth++;
            }

            var combined = string.Join(" | ", messages);
            return combined.Length <= 2000 ? combined : combined[..2000];
        }

        private static bool IsInputTooLargeMessage(string message)
        {
            var lowered = message.ToLowerInvariant();
            var terms = new[]
            {
                "too large",
                "too big",
                "maximum limit",
                "request entity too large",
                "payload too large",
                "exceeds limit",
                "image size",
                "max image"
            };
            return terms.Any(lowered.Contains);
        }
    }
}
