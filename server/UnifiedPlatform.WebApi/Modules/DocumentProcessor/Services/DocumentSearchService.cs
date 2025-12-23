using System.Data.Common;
using Dapper;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.WebApi.Modules.DocumentProcessor.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DocumentProcessor.Services
{
    public interface IDocumentSearchService
    {
        Task<List<DocumentSearchResponse>> SearchDocuments(DocumentSearchRequest request);
    }

    public class DocumentSearchService : IDocumentSearchService
    {
        private readonly UnifiedPlatformDataContext _context;
        private readonly IConfigurationService _configurationService;
        private readonly IEmbeddingService _embeddingService;

        public DocumentSearchService(
            IConfigurationService configurationService,
            UnifiedPlatformDataContext context,
            IEmbeddingService embeddingService
        )
        {
            _configurationService = configurationService;
            _context = context;
            _embeddingService = embeddingService;
        }

        public async Task<List<DocumentSearchResponse>> SearchDocuments(DocumentSearchRequest request)
        {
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
                getTopChunksSql += " AND dg.Code = @GroupCode";

            getTopChunksSql += " ORDER BY SimilarityScore ASC";

            var topResults = (await connection.QueryAsync<DocumentTopChunksSearchResponse>(getTopChunksSql, new
            {
                TopK = request.TopK,
                PromptVector = System.Text.Json.JsonSerializer.Serialize(queryVector),
                GroupCode = request.DocumentGroupCode
            })).AsList();

            if (topResults.Any())
            {
                var bufferCount = _configurationService.DocumentSearchConfig.ContextBufferCount;
                var contextIds = topResults
                    .SelectMany(r =>
                        GetTotalContextChunkIds(r.ChunkId, bufferCount))
                    .Distinct()
                    .ToList();

                var documentSearchResponses = await GetDocumentSearchResponses(connection, contextIds, request.DocumentGroupCode);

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

        private async Task<List<DocumentSearchResponse>> GetDocumentSearchResponses(DbConnection connection, List<int> chunkIds, Guid? documentGroupCode)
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
                getContextSql += " AND dg.Code = @GroupCode";

            getContextSql += " ORDER BY DocumentId, ChunkId ASC";

            var contextResults = (await connection.QueryAsync<DocumentSearchResponse>(getContextSql, new
            {
                GroupCode = documentGroupCode,
                ChunkIds = chunkIds
            })).AsList();

            return contextResults;
        }
    }
}
