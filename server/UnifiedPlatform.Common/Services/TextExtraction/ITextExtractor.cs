using UnifiedPlatform.Common.Results;

namespace UnifiedPlatform.Common.Services.TextExtraction
{
    public interface ITextExtractor
    {
        /// <summary>
        /// Asynchronously extracts text using the specified extraction options and returns the result as a strongly
        /// typed object.
        /// </summary>
        /// <remarks>This method is asynchronous and should be awaited. Ensure that the provided options
        /// are valid to avoid exceptions during extraction.</remarks>
        /// <typeparam name="T">The type of the result object to return. Must be a reference type with a parameterless constructor.</typeparam>
        /// <param name="options">The options that define the parameters for the text extraction process, including the source and extraction
        /// criteria. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see cref="Result{T}"/> object
        /// with the extracted text data.</returns>
        Task<Result<T>> ExtractText<T>(TextExtractionOptions options) where T : class, new();

        /// <summary>
        /// Asynchronously extracts text from a specified source and returns the extracted content along with associated
        /// metadata.
        /// </summary>
        /// <remarks>This method is asynchronous and should be awaited. Ensure that the provided options
        /// are valid and meet any necessary preconditions for successful extraction.</remarks>
        /// <typeparam name="T">The type of the result object that contains metadata, which must be a reference type with a parameterless
        /// constructor.</typeparam>
        /// <param name="options">The options that configure the text extraction process, including the source location and extraction
        /// settings. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a Result object with a
        /// TextExtractionResult of type T, which includes the extracted text and related metadata.</returns>
        Task<Result<TextExtractionResult<T>>> ExtractTextWithMetadata<T>(TextExtractionOptions options) where T : class, new();
    }
}
