using System.Data.Common;
using Dapper;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services
{
    /// <summary>
    /// Service for searching processed documents using vector similarity.
    /// </summary>
    public interface IDocumentSearchService
    {
        /// <summary>
        /// Searches for documents and their content chunks based on a semantic query.
        /// </summary>
        /// <param name="request">The search request containing the query text and filters.</param>
        /// <returns>A list of document search results with context chunks.</returns>
        Task<List<DocumentSearchResponse>> SearchDocuments(DocumentSearchRequest request);
    }

    public class DocumentSearchService : IDocumentSearchService
    {
        private readonly UnifiedPlatformDataContext _context;
        private readonly IConfigurationService _configurationService;
        private readonly IEmbeddingService _embeddingService;
        private readonly IDocumentGroupSecurityService _securityService;

        public DocumentSearchService(
            IConfigurationService configurationService,
            UnifiedPlatformDataContext context,
            IEmbeddingService embeddingService,
            IDocumentGroupSecurityService securityService
        )
        {
            _configurationService = configurationService;
            _context = context;
            _embeddingService = embeddingService;
            _securityService = securityService;
        }

        /// <inheritdoc />
        public async Task<List<DocumentSearchResponse>> SearchDocuments(DocumentSearchRequest request)
        {
            var accessibleIds = new List<int>();

            // If a specific group is requested, check access
            if (request.DocumentGroupCode.HasValue)
            {
                var documentGroup = await _context.DocumentProcessingDocumentGroups
                    .FirstOrDefaultAsync(x => x.Code == request.DocumentGroupCode.Value && !x.IsDeleted);

                if (documentGroup == null)
                {
                    return new List<DocumentSearchResponse>();
                }

                var hasAccess = await _securityService.UserHasAccessToDocumentGroupAsync(documentGroup.Id);
                if (!hasAccess)
                {
                    return new List<DocumentSearchResponse>();
                }
            }
            else
            {
                // If searching all groups, get only accessible group IDs and filter
                accessibleIds = await _securityService.GetAccessibleDocumentGroupIdsAsync();
                if (!accessibleIds.Any())
                {
                    return new List<DocumentSearchResponse>();
                }
            }

            var results = new List<DocumentSearchResponse>();
            var queryVector = await _embeddingService.GetEmbeddingAsync(request.Query);

            using var connection = _context.Database.GetDbConnection();

            var getTopChunksSql = """
                SELECT TOP (@TopK)
                    dc.DocumentId,
                    dc.ChunkId,
                    VECTOR_DISTANCE('COSINE', CAST(@PromptVector AS VECTOR(768)), dc.Embedding) as SimilarityScore
                FROM [DocumentProcessing].[DocumentChunks] dc
                INNER JOIN [DocumentProcessing].[Documents] d ON dc.DocumentId = d.Id
                INNER JOIN [DocumentProcessing].[DocumentGroups] dg ON d.DocumentGroupId = dg.Id
                WHERE dc.IsDeleted = 0
                AND d.IsDeleted = 0
                AND dg.IsDeleted = 0
                """;

            if (request.DocumentGroupCode.HasValue)
            {
                getTopChunksSql += " AND dg.Code = @GroupCode";
            }
            else
            {
                getTopChunksSql += " AND dg.Id IN @AccessibleIds";
            }

            getTopChunksSql += " ORDER BY SimilarityScore ASC";

            var topResults = (await connection.QueryAsync<DocumentTopChunksSearchResponse>(getTopChunksSql, new
            {
                TopK = request.TopK,
                PromptVector = System.Text.Json.JsonSerializer.Serialize(queryVector),
                GroupCode = request.DocumentGroupCode,
                AccessibleIds = accessibleIds
            })).AsList();

            if (topResults.Any())
            {
                var bufferCount = _configurationService.DocumentSearchConfig.ContextBufferCount;
                var contextIds = topResults
                    .SelectMany(r =>
                        GetTotalContextChunkIds(r.ChunkId, bufferCount))
                    .Distinct()
                    .ToList();

                var documentSearchResponses = await GetDocumentSearchResponses(connection, contextIds, request.DocumentGroupCode, accessibleIds);

                results.AddRange(documentSearchResponses);
            }

            return results;
        }

        private List<int> GetTotalContextChunkIds(int chunkId, int bufferCount)
        {
            var surroundingIds = new List<int> { chunkId };

            for (int i = 1; i <= bufferCount; i++)
            {
                surroundingIds.Add(chunkId - i);
                surroundingIds.Add(chunkId + i);
            }

            return surroundingIds;
        }

        private async Task<List<DocumentSearchResponse>> GetDocumentSearchResponses(DbConnection connection, List<int> chunkIds, Guid? documentGroupCode, List<int> accessibleIds)
        {
            var getContextSql = """
                    SELECT
                        dc.Id as Id,
                        dc.DocumentId,
                        dc.ChunkId,
                        d.FileName,
                        d.FileUrl,
                        dc.Content,
                        dc.Headings,
                        dc.PageNumber
                    FROM [DocumentProcessing].[DocumentChunks] dc
                    INNER JOIN [DocumentProcessing].[Documents] d ON dc.DocumentId = d.Id
                    INNER JOIN [DocumentProcessing].[DocumentGroups] dg ON d.DocumentGroupId = dg.Id
                    WHERE dc.IsDeleted = 0
                    AND d.IsDeleted = 0
                    AND dg.IsDeleted = 0
                    AND dc.ChunkId IN @ChunkIds
                    """;

            if (documentGroupCode.HasValue)
            {
                getContextSql += " AND dg.Code = @GroupCode";
            }
            else
            {
                getContextSql += " AND dg.Id IN @AccessibleIds";
            }

            getContextSql += " ORDER BY DocumentId, ChunkId ASC";

            var contextResults = (await connection.QueryAsync<DocumentSearchResponse>(getContextSql, new
            {
                GroupCode = documentGroupCode,
                ChunkIds = chunkIds,
                AccessibleIds = accessibleIds
            })).AsList();

            return contextResults;
        }
    }
}
