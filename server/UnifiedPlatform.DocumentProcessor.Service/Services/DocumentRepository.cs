using UnifiedPlatform.DocumentProcessor.Service.Models;

namespace UnifiedPlatform.DocumentProcessor.Service.Services
{
    public interface IDocumentRepository
    {
        Task UpdateChunkingStartAsync(string folderName, string fileName, CancellationToken stoppingToken);
        Task UpdateChunkingEndAsync(string folderName, string fileName, CancellationToken stoppingToken);
        Task<int> GetDocumentIdAsync(string folderName, string fileName, CancellationToken stoppingToken);
        Task UpdateEmbeddingStartAsync(int documentId, CancellationToken stoppingToken);
        Task UpdateEmbeddingEndAsync(int documentId, CancellationToken stoppingToken);
        Task StoreChunkEmbeddingAsync(int documentId, DoclingChunk chunk, List<float> embedding, CancellationToken stoppingToken);
    }

    public class DocumentRepository : IDocumentRepository
    {
        private readonly IDbConnectionFactory _dbConnectionFactory;

        public DocumentRepository(IDbConnectionFactory dbConnectionFactory)
        {
            _dbConnectionFactory = dbConnectionFactory;
        }

        public async Task UpdateChunkingStartAsync(string folderName, string fileName, CancellationToken stoppingToken)
        {
            using var connection = _dbConnectionFactory.CreateConnection();
            const string sql = """
                UPDATE Document
                SET ChunkingStartUTC = @ChunkingStartUTC
                FROM [DocumentProcessing].[Documents] AS Document
                JOIN [DocumentProcessing].[DocumentGroups] AS DocumentGroup ON DocumentGroup.Id = Document.DocumentGroupId
                WHERE DocumentGroup.Code = @Code AND Document.FileName = @FileName
                """;

            await Dapper.SqlMapper.ExecuteAsync(connection, sql, new { ChunkingStartUTC = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Code = folderName, FileName = fileName });
        }

        public async Task UpdateChunkingEndAsync(string folderName, string fileName, CancellationToken stoppingToken)
        {
            using var connection = _dbConnectionFactory.CreateConnection();
            const string sql = """
                UPDATE Document
                SET ChunkingEndUTC = @ChunkingEndUTC
                FROM [DocumentProcessing].[Documents] AS Document
                JOIN [DocumentProcessing].[DocumentGroups] AS DocumentGroup ON DocumentGroup.Id = Document.DocumentGroupId
                WHERE DocumentGroup.Code = @Code AND Document.FileName = @FileName
                """;
            await Dapper.SqlMapper.ExecuteAsync(connection, sql, new { ChunkingEndUTC = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Code = folderName, FileName = fileName });
        }

        public async Task<int> GetDocumentIdAsync(string folderName, string fileName, CancellationToken stoppingToken)
        {
            using var connection = _dbConnectionFactory.CreateConnection();
            const string sql = """
                SELECT Document.Id FROM [DocumentProcessing].[Documents] AS Document
                JOIN [DocumentProcessing].[DocumentGroups] AS DocumentGroup ON DocumentGroup.Id = Document.DocumentGroupId
                WHERE DocumentGroup.Code = @Code AND Document.FileName = @FileName
                """;
            return await Dapper.SqlMapper.QuerySingleAsync<int>(connection, sql, new { Code = folderName, FileName = fileName });
        }

        public async Task UpdateEmbeddingStartAsync(int documentId, CancellationToken stoppingToken)
        {
            using var connection = _dbConnectionFactory.CreateConnection();
            const string sql = """
                UPDATE [DocumentProcessing].[Documents]
                SET EmbedStartUTC = @EmbedStartUTC
                WHERE Id = @Id
                """;
            await Dapper.SqlMapper.ExecuteAsync(connection, sql, new { EmbedStartUTC = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Id = documentId });
        }

        public async Task UpdateEmbeddingEndAsync(int documentId, CancellationToken stoppingToken)
        {
            using var connection = _dbConnectionFactory.CreateConnection();
            const string sql = """
                UPDATE [DocumentProcessing].[Documents]
                SET EmbedEndUTC = @EmbedEndUTC
                WHERE Id = @Id
                """;
            await Dapper.SqlMapper.ExecuteAsync(connection, sql, new { EmbedEndUTC = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), Id = documentId });
        }

        public async Task StoreChunkEmbeddingAsync(int documentId, DoclingChunk chunk, List<float> embedding, CancellationToken stoppingToken)
        {
            using var connection = _dbConnectionFactory.CreateConnection();
            const string sql = """
                INSERT INTO [DocumentProcessing].[DocumentChunks] (
                    [DocumentId],
                    [ChunkId],
                    [Headings],
                    [Content],
                    [ElementType],
                    [PageNumber],
                    [BBoxL],
                    [BBoxT],
                    [BBoxR],
                    [BBoxB],
                    [BBoxOrigin],
                    [CharSpanStart],
                    [CharSpanEnd],
                    [Embedding],
                    [CreatedUTC],
                    [CreatedBy],
                    [ModifiedUTC],
                    [ModifiedBy]
                )
                VALUES (
                    @DocumentId,
                    @ChunkId,
                    @Headings,
                    @Content,
                    @ElementType,
                    @PageNumber,
                    @BBoxL,
                    @BBoxT,
                    @BBoxR,
                    @BBoxB,
                    @BBoxOrigin,
                    @CharSpanStart,
                    @CharSpanEnd,
                    CAST(@EmbeddingJson AS VECTOR(768)),
                    @CreatedUTC,
                    @CreatedBy,
                    @ModifiedUTC,
                    @ModifiedBy
                );
                """;

            var firstDocItem = chunk.Meta?.DocItems?.FirstOrDefault();

            await Dapper.SqlMapper.ExecuteAsync(connection, sql, new
            {
                DocumentId = documentId,
                ChunkId = chunk.Id,
                Headings = string.Join(" ", chunk.Meta?.Headings ?? Enumerable.Empty<string>()),
                Content = chunk.Text,
                ElementType = chunk.ElementType,
                PageNumber = firstDocItem?.Prov?.FirstOrDefault()?.PageNo,
                BBoxL = firstDocItem?.Prov.FirstOrDefault()?.BBox?.L,
                BBoxT = firstDocItem?.Prov.FirstOrDefault()?.BBox?.T,
                BBoxR = firstDocItem?.Prov.FirstOrDefault()?.BBox?.R,
                BBoxB = firstDocItem?.Prov.FirstOrDefault()?.BBox?.B,
                BBoxOrigin = firstDocItem?.Prov.FirstOrDefault()?.BBox?.CoordOrigin,
                CharSpanStart = firstDocItem?.Prov.FirstOrDefault()?.CharSpan.FirstOrDefault(),
                CharSpanEnd = firstDocItem?.Prov.FirstOrDefault()?.CharSpan.LastOrDefault(),
                EmbeddingJson = System.Text.Json.JsonSerializer.Serialize(embedding),
                CreatedUTC = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                CreatedBy = "EmbeddingWorker",
                ModifiedUTC = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                ModifiedBy = "EmbeddingWorker"
            });
        }
    }
}
