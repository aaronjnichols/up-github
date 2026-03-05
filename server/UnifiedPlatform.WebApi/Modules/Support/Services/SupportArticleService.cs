using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.SupportSchema;
using UnifiedPlatform.WebApi.Modules.Support.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Support.Services;

public class SupportArticleService : ISupportArticleService
{
    private readonly UnifiedPlatformDataContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IMemoryCache _cache;
    private readonly ILogger<SupportArticleService> _logger;

    private const string CacheKeyPublished = "Support_Articles_Published";
    private const string CacheKeyAll = "Support_Articles_All";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(15);
    private const int MaxContentSizeBytes = 1_048_576; // 1MB
    private const int MaxTitleLength = 200;
    private const int MaxSummaryLength = 500;
    private const int MaxAuditUserLength = 100;
    private const byte PublishedStatus = 0;
    private const byte ArchivedStatus = 1;

    public SupportArticleService(
        UnifiedPlatformDataContext context,
        ICurrentUserService currentUserService,
        IMemoryCache cache,
        ILogger<SupportArticleService> logger)
    {
        _context = context;
        _currentUserService = currentUserService;
        _cache = cache;
        _logger = logger;
    }

    public async Task<Result<IEnumerable<SupportArticleListDto>>> GetPublishedAsync()
    {
        if (_cache.TryGetValue(CacheKeyPublished, out IEnumerable<SupportArticleListDto>? cached) && cached is not null)
            return cached.ToList();

        var items = await _context.SupportArticles
            .Where(x => x.Status == 0)
            .OrderByDescending(x => x.ModifiedAt ?? x.CreatedAt)
            .Select(x => ToListDto(x))
            .ToListAsync();

        _cache.Set(CacheKeyPublished, items, CacheDuration);
        return items;
    }

    public async Task<Result<IEnumerable<SupportArticleListDto>>> GetAllAsync()
    {
        if (_cache.TryGetValue(CacheKeyAll, out IEnumerable<SupportArticleListDto>? cached) && cached is not null)
            return cached.ToList();

        var items = await _context.SupportArticles
            .OrderByDescending(x => x.ModifiedAt ?? x.CreatedAt)
            .Select(x => ToListDto(x))
            .ToListAsync();

        _cache.Set(CacheKeyAll, items, CacheDuration);
        return items;
    }

    public async Task<Result<SupportArticleDetailDto>> GetBySlugAsync(string slug)
    {
        if (string.IsNullOrWhiteSpace(slug))
            return Error.Validation("Slug is required.");

        var article = await _context.SupportArticles
            .FirstOrDefaultAsync(x => x.Slug == slug && x.Status == PublishedStatus);

        if (article is null)
            return Error.NotFound("Article", slug);

        return ToDetailDto(article);
    }

    public async Task<Result<SupportArticleDetailDto>> GetByIdAsync(int id)
    {
        var article = await _context.SupportArticles.FindAsync(id);
        if (article is null)
            return Error.NotFound("Article", id);

        return ToDetailDto(article);
    }
    public async Task<Result<SupportArticleDetailDto>> CreateAsync(SupportArticleCreateRequest request)
    {
        var title = request.Title?.Trim();
        var summary = request.Summary?.Trim();
        var contentJson = request.ContentJson?.Trim();
        if (string.IsNullOrWhiteSpace(title))
            return Error.Validation("Title is required.");
        if (title.Length > MaxTitleLength)
            return Error.Validation($"Title cannot exceed {MaxTitleLength} characters.");
        if (string.IsNullOrWhiteSpace(summary))
            return Error.Validation("Summary is required.");
        if (summary.Length > MaxSummaryLength)
            return Error.Validation($"Summary cannot exceed {MaxSummaryLength} characters.");
        if (string.IsNullOrWhiteSpace(contentJson))
            return Error.Validation("ContentJson is required.");

        // Validate content size
        var contentSize = Encoding.UTF8.GetByteCount(contentJson);
        if (contentSize > MaxContentSizeBytes)
            return Error.Validation($"Content size ({contentSize} bytes) exceeds maximum allowed ({MaxContentSizeBytes} bytes).");

        // Validate JSON
        if (!IsValidJson(contentJson))
            return Error.Validation("ContentJson must be valid JSON.");

        // Generate slug
        var slug = GenerateSlug(title);
        if (await _context.SupportArticles.AnyAsync(x => x.Slug == slug))
            slug = $"{slug}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var currentUser = NormalizeAuditUser(_currentUserService.GetCurrentUser());

        var article = new SupportArticle
        {
            Slug = slug,
            Title = title,
            Summary = summary,
            ContentJson = contentJson,
            Status = PublishedStatus,
            CreatedAt = now,
            CreatedBy = currentUser,
            ModifiedAt = now,
            ModifiedBy = currentUser
        };

        _context.SupportArticles.Add(article);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Failed to create support article {Title}", title);
            return Error.Validation("Unable to create article with the provided values.");
        }

        if (article.Status != PublishedStatus)
        {
            article.Status = PublishedStatus;
            await _context.SaveChangesAsync();
        }

        InvalidateCache();

        _logger.LogInformation("Created support article {Id}: {Title}", article.Id, article.Title);
        return ToDetailDto(article);
    }

    public async Task<Result<SupportArticleDetailDto>> UpdateAsync(int id, SupportArticleUpdateRequest request)
    {
        var article = await _context.SupportArticles.FindAsync(id);
        if (article is null)
            return Error.NotFound("Article", id);
        var title = request.Title?.Trim();
        var summary = request.Summary?.Trim();
        var contentJson = request.ContentJson?.Trim();
        if (string.IsNullOrWhiteSpace(title))
            return Error.Validation("Title is required.");
        if (title.Length > MaxTitleLength)
            return Error.Validation($"Title cannot exceed {MaxTitleLength} characters.");
        if (string.IsNullOrWhiteSpace(summary))
            return Error.Validation("Summary is required.");
        if (summary.Length > MaxSummaryLength)
            return Error.Validation($"Summary cannot exceed {MaxSummaryLength} characters.");
        if (string.IsNullOrWhiteSpace(contentJson))
            return Error.Validation("ContentJson is required.");

        // Validate content size
        var contentSize = Encoding.UTF8.GetByteCount(contentJson);
        if (contentSize > MaxContentSizeBytes)
            return Error.Validation($"Content size ({contentSize} bytes) exceeds maximum allowed ({MaxContentSizeBytes} bytes).");

        // Validate JSON
        if (!IsValidJson(contentJson))
            return Error.Validation("ContentJson must be valid JSON.");

        // Update slug if title changed
        if (article.Title != title)
        {
            var newSlug = GenerateSlug(title);
            if (await _context.SupportArticles.AnyAsync(x => x.Slug == newSlug && x.Id != id))
                newSlug = $"{newSlug}-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}";
            article.Slug = newSlug;
        }

        var wasArchived = article.Status == ArchivedStatus;
        var shouldArchive = request.Status == ArchivedStatus;

        article.Title = title;
        article.Summary = summary;
        article.ContentJson = contentJson;
        article.Status = request.Status;
        article.ModifiedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        article.ModifiedBy = NormalizeAuditUser(_currentUserService.GetCurrentUser());

        if (shouldArchive && !wasArchived)
        {
            var activeMappings = await _context.ErrorCodeMappings
                .Where(mapping => mapping.ArticleId == id && mapping.IsActive)
                .ToListAsync();

            foreach (var mapping in activeMappings)
            {
                mapping.IsActive = false;
            }

            if (activeMappings.Count > 0)
            {
                _logger.LogInformation(
                    "Deactivated {MappingCount} active mappings for archived support article {ArticleId}",
                    activeMappings.Count,
                    id);
            }
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Failed to update support article {Id}", id);
            return Error.Validation("Unable to update article with the provided values.");
        }
        InvalidateCache();

        _logger.LogInformation("Updated support article {Id}: {Title}", article.Id, article.Title);
        return ToDetailDto(article);
    }

    public async Task<Result> DeleteAsync(int id)
    {
        var article = await _context.SupportArticles.FindAsync(id);
        if (article is null)
            return Error.NotFound("Article", id);

        _context.SupportArticles.Remove(article);
        await _context.SaveChangesAsync();
        InvalidateCache();

        _logger.LogInformation("Deleted support article {Id}: {Title}", id, article.Title);
        return Result.Success();
    }

    private void InvalidateCache()
    {
        _cache.Remove(CacheKeyPublished);
        _cache.Remove(CacheKeyAll);
    }

    private static bool IsValidJson(string json)
    {
        try
        {
            JsonDocument.Parse(json);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string GenerateSlug(string title)
    {
        var slug = title.ToLower();
        slug = Regex.Replace(slug, @"[^a-z0-9\s-]", "");
        slug = Regex.Replace(slug, @"\s+", "-");
        slug = Regex.Replace(slug, @"-+", "-").Trim('-');
        return slug.Length > 120 ? slug[..120].TrimEnd('-') : slug;
    }

    private static string NormalizeAuditUser(string? userName)
    {
        var normalized = string.IsNullOrWhiteSpace(userName) ? "System" : userName.Trim();
        return normalized.Length > MaxAuditUserLength ? normalized[..MaxAuditUserLength] : normalized;
    }

    private static SupportArticleListDto ToListDto(SupportArticle x) => new(
        x.Id, x.Title, x.Slug, x.Summary, x.Status, x.CreatedAt, x.ModifiedAt);

    private static SupportArticleDetailDto ToDetailDto(SupportArticle x) => new(
        x.Id, x.Title, x.Slug, x.Summary, x.ContentJson,
        x.Status, x.CreatedAt, x.CreatedBy, x.ModifiedAt, x.ModifiedBy);
}

