using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels
{
    /// <summary>
    /// Represents a request to search for documents based on a query.
    /// </summary>
    public class DocumentSearchRequest
    {
        /// <summary>
        /// Gets or sets the search query string.
        /// </summary>
        public required string Query { get; set; }

        /// <summary>
        /// Gets or sets the number of top results to return. Defaults to 10.
        /// </summary>
        public int TopK { get; set; } = 10;

        /// <summary>
        /// Gets or sets the optional document group code to filter the search.
        /// </summary>
        public Guid? DocumentGroupCode { get; set; }
    }

    /// <summary>
    /// Represents a single search result for a document chunk.
    /// </summary>
    public class DocumentSearchResponse
    {
        /// <summary>
        /// Gets or sets the unique identifier for the search result.
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the document.
        /// </summary>
        public int DocumentId { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the specific chunk within the document.
        /// </summary>
        public long ChunkId { get; set; }

        /// <summary>
        /// Gets or sets the name of the file.
        /// </summary>
        public required string FileName { get; set; }

        /// <summary>
        /// Gets or sets the URL of the file.
        /// </summary>
        public required string FileUrl { get; set; }

        /// <summary>
        /// Gets or sets the content of the document chunk.
        /// </summary>
        public required string Content { get; set; }

        /// <summary>
        /// Gets or sets the headings associated with the document chunk.
        /// </summary>
        public required string Headings { get; set; }

        /// <summary>
        /// Gets or sets the page number where the chunk is located, if available.
        /// </summary>
        public int? PageNumber { get; set; }
    }

    /// <summary>
    /// Represents a search response containing the top chunks and their similarity scores.
    /// </summary>
    public class DocumentTopChunksSearchResponse
    {
        /// <summary>
        /// Gets or sets the identifier for the document.
        /// </summary>
        public int DocumentId { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the specific chunk.
        /// </summary>
        public int ChunkId { get; set; }

        /// <summary>
        /// Gets or sets the similarity score of the chunk relative to the search query.
        /// </summary>
        public double SimilarityScore { get; set; }
    }

    /// <summary>
    /// Represents the response containing a generated summary and the chunks used to create it.
    /// </summary>
    public class DocumentSummaryResponse
    {
        /// <summary>
        /// Gets or sets the generated summary text.
        /// </summary>
        [JsonPropertyName("answer")]
        public required string Answer { get; set; }

        /// <summary>
        /// Gets or sets the collection of document chunks that were used in generating the response.
        /// </summary>
        [JsonPropertyName("chunks_used")]
        public List<DocumentSummaryResponseChunk> ChunksUsed { get; set; } = new();
    }

    /// <summary>
    /// Represents a reference to a document chunk used in a summary.
    /// </summary>
    public class DocumentSummaryResponseChunk
    {
        /// <summary>
        /// Gets or sets the identifier for the document.
        /// </summary>
        [JsonPropertyName("document_id")]
        public int DocumentId { get; set; }

        /// <summary>
        /// Gets or sets the identifier for the specific chunk.
        /// </summary>
        [JsonPropertyName("chunk_id")]
        public long ChunkId { get; set; }

        /// <summary>
        /// Gets or sets the name of the file.
        /// </summary>
        [JsonPropertyName("file_name")]
        public required string FileName { get; set; }

        /// <summary>
        /// Gets or sets the URL of the file.
        /// </summary>
        [JsonPropertyName("file_url")]
        public required string FileUrl { get; set; }

        /// <summary>
        /// Gets or sets the page number where the chunk is located, if available.
        /// </summary>
        [JsonPropertyName("page_number")]
        public int? PageNumber { get; set; }
    }

    /// <summary>
    /// Represents the final search result including the generated answer and relevant document chunks.
    /// </summary>
    public class DocumentSearchResult
    {
        /// <summary>
        /// Gets or sets the generated answer based on the search query and context.
        /// </summary>
        public required string Answer { get; set; }

        /// <summary>
        /// Gets or sets the list of relevant document chunks used to provide the answer.
        /// </summary>
        public required List<DocumentSearchResponse> Chunks { get; set; } = new();
    }
}
