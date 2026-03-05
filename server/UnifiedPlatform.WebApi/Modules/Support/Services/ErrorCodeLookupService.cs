using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.SupportSchema;
using UnifiedPlatform.WebApi.Modules.Support.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Support.Services;

public class ErrorCodeLookupService : IErrorCodeLookupService
{
    private readonly UnifiedPlatformDataContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILogger<ErrorCodeLookupService> _logger;
    private const byte ArchivedArticleStatus = 1;
    private const int MaxErrorCodeLength = 100;
    private const int MaxDescriptionLength = 200;
    private const int MaxAuditUserLength = 100;

    public ErrorCodeLookupService(
        UnifiedPlatformDataContext context,
        ICurrentUserService currentUserService,
        ILogger<ErrorCodeLookupService> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<ErrorCodeMappingDto>>> GetAllMappingsAsync(bool includeInactive = true)
    {
        var mappings = await _context.ErrorCodeMappings
            .Where(m =>
                includeInactive
                || (m.IsActive && m.Article != null && m.Article.Status != ArchivedArticleStatus))
            .Include(m => m.Article)
            .OrderBy(m => m.ErrorCode)
            .ThenBy(m => m.Article.Title)
            .Select(m => new ErrorCodeMappingDto(
                m.Id,
                m.ErrorCode,
                m.ArticleId,
                m.Article != null ? m.Article.Title : "Unknown",
                m.Article != null ? m.Article.Slug : null,
                m.Description,
                m.IsActive && m.Article != null && m.Article.Status != ArchivedArticleStatus
            ))
            .ToListAsync();

        return mappings;
    }

    public async Task<Result<ErrorCodeMappingDto>> CreateMappingAsync(ErrorCodeMappingCreateRequest request)
    {
        var errorCode = request.ErrorCode?.Trim();
        var description = request.Description?.Trim();
        if (string.IsNullOrWhiteSpace(errorCode))
            return Error.Validation("Error code is required.");

        if (errorCode.Length > MaxErrorCodeLength)
            return Error.Validation($"Error code cannot exceed {MaxErrorCodeLength} characters.");

        if (string.IsNullOrWhiteSpace(description))
            return Error.Validation("Description is required.");

        if (description.Length > MaxDescriptionLength)
            return Error.Validation($"Description cannot exceed {MaxDescriptionLength} characters.");

        if (await _context.ErrorCodeMappings.AnyAsync(m => m.ErrorCode == errorCode && m.ArticleId == request.ArticleId))
            return Error.Validation($"A mapping for error code '{errorCode}' and article '{request.ArticleId}' already exists.");

        var articleExists = await _context.SupportArticles.AnyAsync(a => a.Id == request.ArticleId);
        if (!articleExists)
            return Error.NotFound("Article", request.ArticleId);

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var currentUser = NormalizeAuditUser(_currentUserService.GetCurrentUser());

        var mapping = new ErrorCodeMapping
        {
            ErrorCode = errorCode,
            ArticleId = request.ArticleId,
            Description = description,
            IsActive = true,
            CreatedAt = now,
            CreatedBy = currentUser
        };

        _context.ErrorCodeMappings.Add(mapping);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Failed to create error code mapping for {ErrorCode}", errorCode);
            return TranslateDbUpdateException(ex, errorCode, request.ArticleId, true);
        }

        _logger.LogInformation("Created error code mapping: {ErrorCode} -> Article {ArticleId}",
            errorCode, request.ArticleId);

        var created = await _context.ErrorCodeMappings
            .Include(m => m.Article)
            .FirstAsync(m => m.Id == mapping.Id);

        return new ErrorCodeMappingDto(
            created.Id,
            created.ErrorCode,
            created.ArticleId,
            created.Article?.Title ?? "Unknown",
            created.Article?.Slug,
            created.Description,
            created.IsActive && created.Article?.Status != ArchivedArticleStatus
        );
    }

    public async Task<Result<ErrorCodeMappingDto>> UpdateMappingAsync(int id, ErrorCodeMappingUpdateRequest request)
    {
        var mapping = await _context.ErrorCodeMappings
            .Include(m => m.Article)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (mapping is null)
            return Error.NotFound("ErrorCodeMapping", id);

        var errorCode = request.ErrorCode?.Trim();
        var description = request.Description?.Trim();
        if (string.IsNullOrWhiteSpace(errorCode))
            return Error.Validation("Error code is required.");

        if (errorCode.Length > MaxErrorCodeLength)
            return Error.Validation($"Error code cannot exceed {MaxErrorCodeLength} characters.");

        if (string.IsNullOrWhiteSpace(description))
            return Error.Validation("Description is required.");

        if (description.Length > MaxDescriptionLength)
            return Error.Validation($"Description cannot exceed {MaxDescriptionLength} characters.");

        if (errorCode != mapping.ErrorCode || request.ArticleId != mapping.ArticleId)
        {
            if (await _context.ErrorCodeMappings.AnyAsync(m =>
                    m.ErrorCode == errorCode
                    && m.ArticleId == request.ArticleId
                    && m.Id != id))
            {
                return Error.Validation(
                    $"A mapping for error code '{errorCode}' and article '{request.ArticleId}' already exists.");
            }
        }

        var articleExists = await _context.SupportArticles.AnyAsync(a => a.Id == request.ArticleId);
        if (!articleExists)
            return Error.NotFound("Article", request.ArticleId);

        mapping.ErrorCode = errorCode;
        mapping.ArticleId = request.ArticleId;
        mapping.Description = description;
        mapping.IsActive = true;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Failed to update error code mapping {Id}", id);
            return TranslateDbUpdateException(ex, errorCode, request.ArticleId, false);
        }

        _logger.LogInformation("Updated error code mapping {Id}: {ErrorCode} -> Article {ArticleId}",
            id, errorCode, request.ArticleId);

        await _context.Entry(mapping).ReloadAsync();
        await _context.Entry(mapping).Reference(m => m.Article).LoadAsync();

        return new ErrorCodeMappingDto(
            mapping.Id,
            mapping.ErrorCode,
            mapping.ArticleId,
            mapping.Article?.Title ?? "Unknown",
            mapping.Article?.Slug,
            mapping.Description,
            mapping.IsActive && mapping.Article?.Status != ArchivedArticleStatus
        );
    }

    public async Task<Result> DeleteMappingAsync(int id)
    {
        var mapping = await _context.ErrorCodeMappings.FindAsync(id);
        if (mapping is null)
            return Error.NotFound("ErrorCodeMapping", id);

        _context.ErrorCodeMappings.Remove(mapping);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Deleted error code mapping {Id}", id);
        return Result.Success();
    }

    private static string NormalizeAuditUser(string? userName)
    {
        var normalized = string.IsNullOrWhiteSpace(userName) ? "System" : userName.Trim();
        return normalized.Length > MaxAuditUserLength ? normalized[..MaxAuditUserLength] : normalized;
    }

    private static Error TranslateDbUpdateException(
        DbUpdateException exception,
        string errorCode,
        int articleId,
        bool isCreate)
    {
        if (exception.InnerException is SqlException sqlException)
        {
            return sqlException.Number switch
            {
                2601 or 2627 => Error.Validation(
                    $"A mapping for error code '{errorCode}' and article '{articleId}' already exists."),
                547 => Error.Validation($"Article with id '{articleId}' is invalid or no longer exists."),
                8152 or 2628 => Error.Validation("One or more mapping fields exceed the allowed length."),
                515 => Error.Validation("A required mapping field is missing."),
                _ => Error.Validation(
                    $"Unable to {(isCreate ? "create" : "update")} mapping. SQL error {sqlException.Number}: {sqlException.Message}")
            };
        }

        var innerMessage = exception.InnerException?.Message ?? exception.Message;
        return Error.Validation(
            $"Unable to {(isCreate ? "create" : "update")} mapping. Database error: {innerMessage}");
    }
}
