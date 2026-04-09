using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TitleResearchSchema;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

public class TitleResearchRequestsService(
    UnifiedPlatformDataContext dbContext,
    ICurrentUserService currentUserService,
    IConfigurationService configurationService,
    ITitleResearchBlobStorage blobStorage,
    IRunsheetExporter runsheetExporter) : ITitleResearchRequestsService
{
    private const string PendingStatus = "PENDING";
    private const string ProcessingStatus = "PROCESSING";
    private const string CompletedStatus = "COMPLETED";
    private const string FailedStatus = "FAILED";
    private const string ReviewPendingStatus = "PENDING";
    private const string ReviewInProgressStatus = "IN_PROGRESS";
    private const string ReviewReviewedStatus = "REVIEWED";
    private const string DownloadPathFormat = "/titleresearch/requests/{0}/files/{1}/download";
    private const string SetRunbookPathFormat = "/titleresearch/requests/{0}/sets/{1}/runbook";
    private const string RequestRunbookPathFormat = "/titleresearch/requests/{0}/runbook";
    private const string SetRunbookBlobPathFormat = "{0}/{1}/runsheet.xlsx";
    private const string RunsheetContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly Regex DigitsOnlyRegex = new("^[0-9]+$", RegexOptions.Compiled);
    private static readonly Regex IsoDateRegex = new("^\\d{4}-\\d{2}-\\d{2}$", RegexOptions.Compiled);
    private static readonly string[] EditableFields =
    [
        "instrument",
        "book",
        "page",
        "reception",
        "document_date",
        "filing_date",
        "grantor",
        "grantee",
        "legal_description",
        "comments"
    ];

    public TitleResearchRequestsService(
        UnifiedPlatformDataContext dbContext,
        ICurrentUserService currentUserService,
        IConfigurationService configurationService,
        ITitleResearchBlobStorage blobStorage)
        : this(dbContext, currentUserService, configurationService, blobStorage, new RunsheetExporter())
    {
    }

    public string GetContainerName() => configurationService.TitleResearchConfig.ContainerName;

    public async Task<Result<TitleResearchRequestViewModel>> CreateAsync(
        TitleResearchRequestSubmission submission,
        IReadOnlyDictionary<string, IFormFile> uploadedFiles,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateSubmission(submission, uploadedFiles);
        if (validationError is not null)
        {
            return validationError;
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var currentUser = currentUserService.GetCurrentUser();
        var containerName = GetContainerName();
        var uploadedBlobPaths = new List<string>();
        IDbContextTransaction? transaction = null;

        if (dbContext.Database.IsRelational())
        {
            transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        }

        try
        {
            var requestEntity = new TitleResearchRequest
            {
                Name = "Pending Title Research Request",
                Status = PendingStatus,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser,
                IsDeleted = false
            };

            dbContext.TitleResearchRequests.Add(requestEntity);
            await dbContext.SaveChangesAsync(cancellationToken);

            requestEntity.Name = $"Title Research Request {requestEntity.Id}";
            requestEntity.ModifiedUtc = now;
            requestEntity.ModifiedBy = currentUser;

            var setEntities = new List<TitleResearchRequestSet>(submission.RequestSets.Count);
            for (var index = 0; index < submission.RequestSets.Count; index++)
            {
                var setSubmission = submission.RequestSets[index];
                var setEntity = new TitleResearchRequestSet
                {
                    RequestId = requestEntity.Id,
                    Name = string.IsNullOrWhiteSpace(setSubmission.CorrelationKey)
                        ? $"Request Set {index + 1}"
                        : setSubmission.CorrelationKey.Trim(),
                    Status = PendingStatus,
                    CreatedUtc = now,
                    CreatedBy = currentUser,
                    ModifiedUtc = now,
                    ModifiedBy = currentUser,
                    IsDeleted = false
                };

                setEntities.Add(setEntity);
            }

            dbContext.TitleResearchRequestSets.AddRange(setEntities);
            await dbContext.SaveChangesAsync(cancellationToken);

            for (var setIndex = 0; setIndex < submission.RequestSets.Count; setIndex++)
            {
                var setSubmission = submission.RequestSets[setIndex];
                var setEntity = setEntities[setIndex];

                for (var fileIndex = 0; fileIndex < setSubmission.Files.Count; fileIndex++)
                {
                    var fileSubmission = setSubmission.Files[fileIndex];
                    var uploadedFile = uploadedFiles[fileSubmission.FileKey];
                    var normalizedFileName = Path.GetFileName(fileSubmission.FileName.Trim());
                    var blobPath = BuildRequestFileBlobPath(requestEntity.Id, setEntity.Id, fileIndex, normalizedFileName);

                    await blobStorage.UploadAsync(containerName, blobPath, uploadedFile, cancellationToken);
                    uploadedBlobPaths.Add(blobPath);

                    dbContext.TitleResearchRequestSetFiles.Add(new TitleResearchRequestSetFile
                    {
                        RequestSetId = setEntity.Id,
                        FileName = normalizedFileName,
                        FileType = string.IsNullOrWhiteSpace(uploadedFile.ContentType)
                            ? "application/octet-stream"
                            : uploadedFile.ContentType,
                        FileSize = uploadedFile.Length,
                        FileUrl = blobPath,
                        Status = PendingStatus,
                        ReviewStatus = ReviewPendingStatus,
                        CreatedUtc = now,
                        CreatedBy = currentUser,
                        ModifiedUtc = now,
                        ModifiedBy = currentUser,
                        IsDeleted = false
                    });
                }
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return await GetVisibleByIdAsync(requestEntity.Id, currentUser, true, cancellationToken);
        }
        catch (Exception ex)
        {
            foreach (var blobPath in uploadedBlobPaths)
            {
                try
                {
                    await blobStorage.DeleteIfExistsAsync(containerName, blobPath, cancellationToken);
                }
                catch
                {
                }
            }

            return Error.Internal(ex.Message);
        }
        finally
        {
            if (transaction is not null)
            {
                await transaction.DisposeAsync();
            }
        }
    }

    public async Task<IReadOnlyList<TitleResearchRequestSummaryViewModel>> GetVisibleSummariesAsync(
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.TitleResearchRequests
            .AsNoTracking()
            .Where(x => !x.IsDeleted);

        if (!isAdmin)
        {
            query = query.Where(x => x.CreatedBy == username);
        }

        return await query
            .OrderByDescending(x => x.CreatedUtc)
            .ThenByDescending(x => x.Id)
            .Select(x => new TitleResearchRequestSummaryViewModel
            {
                Id = x.Id,
                Name = x.Name,
                Status = x.Status,
                RequestSetCount = x.TitleResearchRequestSets.Count(s => !s.IsDeleted),
                FileCount = x.TitleResearchRequestSets
                    .Where(s => !s.IsDeleted)
                    .SelectMany(s => s.TitleResearchRequestSetFiles)
                    .Count(f => !f.IsDeleted),
                CompletedFileCount = x.TitleResearchRequestSets
                    .Where(s => !s.IsDeleted)
                    .SelectMany(s => s.TitleResearchRequestSetFiles)
                    .Count(f => !f.IsDeleted && f.Status == CompletedStatus),
                FailedFileCount = x.TitleResearchRequestSets
                    .Where(s => !s.IsDeleted)
                    .SelectMany(s => s.TitleResearchRequestSetFiles)
                    .Count(f => !f.IsDeleted && f.Status == FailedStatus),
                CreatedUtc = x.CreatedUtc,
                CreatedBy = x.CreatedBy,
                ModifiedUtc = x.ModifiedUtc,
                ModifiedBy = x.ModifiedBy,
                ProcessingStartedUtc = x.ProcessingStartedUtc,
                ProcessingCompletedUtc = x.ProcessingCompletedUtc
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<Result<TitleResearchRequestViewModel>> GetVisibleByIdAsync(
        int requestId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.TitleResearchRequests
            .AsNoTracking()
            .Include(x => x.TitleResearchRequestSets.Where(s => !s.IsDeleted))
                .ThenInclude(x => x.TitleResearchRequestSetFiles.Where(f => !f.IsDeleted))
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted, cancellationToken);

        if (entity is null || !CanAccess(entity.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research Request", requestId);
        }

        return MapToDetailViewModel(entity, isAdmin);
    }

    public async Task<Result<TitleResearchRequestViewModel>> RetryFailedStatusesAsync(
        int requestId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            return Error.Forbidden("Only Title Research admins can retry requests.");
        }

        var entity = await dbContext.TitleResearchRequests
            .Include(x => x.TitleResearchRequestSets.Where(s => !s.IsDeleted))
                .ThenInclude(x => x.TitleResearchRequestSetFiles.Where(f => !f.IsDeleted))
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted, cancellationToken);

        if (entity is null || !CanAccess(entity.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research Request", requestId);
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var hasChanges = false;

        foreach (var requestSet in entity.TitleResearchRequestSets)
        {
            foreach (var file in requestSet.TitleResearchRequestSetFiles)
            {
                if (!string.Equals(file.Status, FailedStatus, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                file.Status = PendingStatus;
                file.Log = null;
                file.ProcessingStartedUtc = null;
                file.ProcessingCompletedUtc = null;
                file.ModifiedUtc = now;
                file.ModifiedBy = username;
                hasChanges = true;
            }

            if (!string.Equals(requestSet.Status, FailedStatus, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            requestSet.Status = PendingStatus;
            requestSet.OutputUrl = null;
            requestSet.ProcessingStartedUtc = null;
            requestSet.ProcessingCompletedUtc = null;
            requestSet.ModifiedUtc = now;
            requestSet.ModifiedBy = username;
            hasChanges = true;
        }

        if (string.Equals(entity.Status, FailedStatus, StringComparison.OrdinalIgnoreCase))
        {
            entity.Status = PendingStatus;
            entity.ProcessingStartedUtc = null;
            entity.ProcessingCompletedUtc = null;
            entity.ModifiedUtc = now;
            entity.ModifiedBy = username;
            hasChanges = true;
        }

        if (hasChanges)
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return MapToDetailViewModel(entity, isAdmin);
    }

    public async Task<Result<TitleResearchRequestViewModel>> RetryFailedFileAsync(
        int requestId,
        int requestSetId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (!isAdmin)
        {
            return Error.Forbidden("Only Title Research admins can retry files.");
        }

        var entity = await dbContext.TitleResearchRequests
            .Include(x => x.TitleResearchRequestSets.Where(s => !s.IsDeleted))
                .ThenInclude(x => x.TitleResearchRequestSetFiles.Where(f => !f.IsDeleted))
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted, cancellationToken);

        if (entity is null || !CanAccess(entity.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research Request", requestId);
        }

        var requestSet = entity.TitleResearchRequestSets
            .FirstOrDefault(x => x.Id == requestSetId);
        if (requestSet is null)
        {
            return Error.NotFound("Title Research Request Set", requestSetId);
        }

        var file = requestSet.TitleResearchRequestSetFiles
            .FirstOrDefault(x => x.Id == fileId);
        if (file is null)
        {
            return Error.NotFound("Title Research File", fileId);
        }

        if (!string.Equals(file.Status, FailedStatus, StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation("Only failed files can be retried.");
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        file.Status = PendingStatus;
        file.Log = null;
        file.Response = null;
        file.CorrectedResponse = null;
        file.ReviewStatus = ReviewPendingStatus;
        file.ReviewedUtc = null;
        file.ReviewedBy = null;
        file.ProcessingStartedUtc = null;
        file.ProcessingCompletedUtc = null;
        file.ModifiedUtc = now;
        file.ModifiedBy = username;

        requestSet.Status = PendingStatus;
        requestSet.OutputUrl = null;
        requestSet.ProcessingStartedUtc = null;
        requestSet.ProcessingCompletedUtc = null;
        requestSet.ModifiedUtc = now;
        requestSet.ModifiedBy = username;

        entity.Status = PendingStatus;
        entity.ProcessingStartedUtc = null;
        entity.ProcessingCompletedUtc = null;
        entity.ModifiedUtc = now;
        entity.ModifiedBy = username;

        await dbContext.SaveChangesAsync(cancellationToken);

        return MapToDetailViewModel(entity, isAdmin);
    }

    public async Task<Result<TitleResearchFileDownload>> GetDownloadAsync(
        int requestId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var fileEntity = await dbContext.TitleResearchRequestSetFiles
            .AsNoTracking()
            .Include(x => x.RequestSet)
                .ThenInclude(x => x.Request)
            .FirstOrDefaultAsync(
                x => x.Id == fileId
                    && !x.IsDeleted
                    && x.RequestSetId == x.RequestSet.Id
                    && !x.RequestSet.IsDeleted
                    && x.RequestSet.RequestId == requestId
                    && !x.RequestSet.Request.IsDeleted,
                cancellationToken);

        if (fileEntity is null || !CanAccess(fileEntity.RequestSet.Request.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research File", fileId);
        }

        var stream = await blobStorage.OpenReadAsync(GetContainerName(), GetBlobPath(fileEntity, requestId, fileEntity.RequestSetId), cancellationToken);
        if (stream is null)
        {
            return Error.NotFound("Title Research Blob", fileEntity.FileUrl);
        }

        return new TitleResearchFileDownload
        {
            Content = stream,
            FileName = fileEntity.FileName,
            ContentType = string.IsNullOrWhiteSpace(fileEntity.FileType) ? "application/octet-stream" : fileEntity.FileType
        };
    }

    public async Task<Result<TitleResearchFileDownload>> GetRequestRunbookAsync(
        int requestId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var requestEntity = await dbContext.TitleResearchRequests
            .AsNoTracking()
            .Include(x => x.TitleResearchRequestSets.Where(s => !s.IsDeleted))
                .ThenInclude(x => x.TitleResearchRequestSetFiles.Where(f => !f.IsDeleted))
            .FirstOrDefaultAsync(x => x.Id == requestId && !x.IsDeleted, cancellationToken);

        if (requestEntity is null || !CanAccess(requestEntity.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research Request", requestId);
        }

        var requestFiles = requestEntity.TitleResearchRequestSets
            .SelectMany(x => x.TitleResearchRequestSetFiles)
            .ToList();

        if (!IsRunbookReady(requestFiles))
        {
            return Error.Validation("The full runbook is not available until all reviewable files in the request are reviewed and all remaining files have failed.");
        }

        var aggregateResponse = BuildAggregateExtraction(requestFiles);
        var workbookBytes = await runsheetExporter.CreateXlsxAsync(aggregateResponse, cancellationToken);

        return new TitleResearchFileDownload
        {
            Content = new MemoryStream(workbookBytes, writable: false),
            FileName = $"title-research-request-{requestId}-runsheet.xlsx",
            ContentType = RunsheetContentType
        };
    }

    public async Task<Result<TitleResearchFileDownload>> GetSetRunbookAsync(
        int requestId,
        int requestSetId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var requestSetEntity = await dbContext.TitleResearchRequestSets
            .AsNoTracking()
            .Include(x => x.Request)
            .Include(x => x.TitleResearchRequestSetFiles.Where(f => !f.IsDeleted))
            .FirstOrDefaultAsync(
                x => x.Id == requestSetId
                    && !x.IsDeleted
                    && x.RequestId == requestId
                    && !x.Request.IsDeleted,
                cancellationToken);

        if (requestSetEntity is null || !CanAccess(requestSetEntity.Request.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research Request Set", requestSetId);
        }

        if (!IsRunbookReady(requestSetEntity.TitleResearchRequestSetFiles))
        {
            return Error.Validation("The set runbook is not available until all reviewable files in the set are reviewed and all remaining files have failed.");
        }

        var stream = await blobStorage.OpenReadAsync(GetContainerName(), GetSetRunbookBlobPath(requestId, requestSetId), cancellationToken);
        if (stream is null)
        {
            return Error.NotFound("Title Research Runbook", requestSetId);
        }

        return new TitleResearchFileDownload
        {
            Content = stream,
            FileName = $"title-research-request-{requestId}-set-{requestSetId}-runsheet.xlsx",
            ContentType = RunsheetContentType
        };
    }

    public async Task<Result<TitleResearchFileReviewViewModel>> GetFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var fileEntity = await GetReviewFileEntityAsync(requestId, requestSetId, fileId, cancellationToken);

        if (fileEntity is null || !CanAccess(fileEntity.RequestSet.Request.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research File", fileId);
        }

        return CreateReviewViewModel(fileEntity);
    }

    public async Task<Result<TitleResearchFileReviewViewModel>> SaveFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        TitleResearchFileReviewUpdateRequest request,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var fileEntity = await GetReviewFileEntityAsync(requestId, requestSetId, fileId, cancellationToken);

        if (fileEntity is null || !CanAccess(fileEntity.RequestSet.Request.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research File", fileId);
        }

        var originalResult = GetOriginalExtraction(fileEntity);
        if (originalResult.IsFailure)
        {
            return Result.Failure<TitleResearchFileReviewViewModel>(originalResult.Error);
        }

        if (request.CorrectedExtraction is null)
        {
            return Error.Validation("Corrected extraction is required.");
        }

        var normalizedResult = NormalizeExtraction(request.CorrectedExtraction, originalResult.Value.SchemaVersion, originalResult.Value.ParcelId);
        if (normalizedResult.IsFailure)
        {
            return Result.Failure<TitleResearchFileReviewViewModel>(normalizedResult.Error);
        }

        var wasSetReviewed = string.Equals(GetSetReviewStatus(fileEntity.RequestSet.TitleResearchRequestSetFiles), ReviewReviewedStatus, StringComparison.OrdinalIgnoreCase);
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        fileEntity.CorrectedResponse = JsonSerializer.Serialize(normalizedResult.Value);
        fileEntity.ReviewStatus = ReviewInProgressStatus;
        fileEntity.ReviewedUtc = null;
        fileEntity.ReviewedBy = null;
        fileEntity.ModifiedUtc = now;
        fileEntity.ModifiedBy = username;

        if (wasSetReviewed)
        {
            fileEntity.RequestSet.OutputUrl = null;
            fileEntity.RequestSet.ModifiedUtc = now;
            fileEntity.RequestSet.ModifiedBy = username;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return CreateReviewViewModel(fileEntity);
    }

    public async Task<Result<TitleResearchFileReviewViewModel>> CompleteFileReviewAsync(
        int requestId,
        int requestSetId,
        int fileId,
        string username,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var fileEntity = await GetReviewFileEntityAsync(requestId, requestSetId, fileId, cancellationToken);

        if (fileEntity is null || !CanAccess(fileEntity.RequestSet.Request.CreatedBy, username, isAdmin))
        {
            return Error.NotFound("Title Research File", fileId);
        }

        var effectiveResult = GetEffectiveExtraction(fileEntity);
        if (effectiveResult.IsFailure)
        {
            return Result.Failure<TitleResearchFileReviewViewModel>(effectiveResult.Error);
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        fileEntity.ReviewStatus = ReviewReviewedStatus;
        fileEntity.ReviewedUtc = now;
        fileEntity.ReviewedBy = username;
        fileEntity.ModifiedUtc = now;
        fileEntity.ModifiedBy = username;

        if (AreAllFilesReviewed(fileEntity.RequestSet.TitleResearchRequestSetFiles))
        {
            var aggregateResponse = BuildAggregateExtraction(fileEntity.RequestSet.TitleResearchRequestSetFiles);
            var workbookBytes = await runsheetExporter.CreateXlsxAsync(aggregateResponse, cancellationToken);
            await using var stream = new MemoryStream(workbookBytes, writable: false);
            await blobStorage.UploadAsync(
                GetContainerName(),
                GetSetRunbookBlobPath(requestId, requestSetId),
                stream,
                RunsheetContentType,
                cancellationToken);
            fileEntity.RequestSet.OutputUrl = string.Format(SetRunbookPathFormat, requestId, requestSetId);
            fileEntity.RequestSet.ModifiedUtc = now;
            fileEntity.RequestSet.ModifiedBy = username;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return CreateReviewViewModel(fileEntity);
    }

    private async Task<TitleResearchRequestSetFile?> GetReviewFileEntityAsync(
        int requestId,
        int requestSetId,
        int fileId,
        CancellationToken cancellationToken)
    {
        return await dbContext.TitleResearchRequestSetFiles
            .Include(x => x.RequestSet)
                .ThenInclude(x => x.Request)
            .Include(x => x.RequestSet)
                .ThenInclude(x => x.TitleResearchRequestSetFiles.Where(f => !f.IsDeleted))
            .FirstOrDefaultAsync(
                x => x.Id == fileId
                    && !x.IsDeleted
                    && x.RequestSetId == requestSetId
                    && !x.RequestSet.IsDeleted
                    && x.RequestSet.RequestId == requestId
                    && !x.RequestSet.Request.IsDeleted,
                cancellationToken);
    }

    private static bool CanAccess(string createdBy, string username, bool isAdmin)
        => isAdmin || string.Equals(createdBy, username, StringComparison.OrdinalIgnoreCase);

    private static Error? ValidateSubmission(
        TitleResearchRequestSubmission submission,
        IReadOnlyDictionary<string, IFormFile> uploadedFiles)
    {
        if (submission.RequestSets.Count == 0)
        {
            return Error.Validation("At least one request set is required.");
        }

        var metadataKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var requestSet in submission.RequestSets)
        {
            if (requestSet.Files.Count == 0)
            {
                return Error.Validation("Each request set must include at least one file.");
            }

            foreach (var file in requestSet.Files)
            {
                if (string.IsNullOrWhiteSpace(file.FileKey))
                {
                    return Error.Validation("Each file entry must include a multipart file key.");
                }

                if (string.IsNullOrWhiteSpace(file.FileName))
                {
                    return Error.Validation("Each file entry must include an original file name.");
                }

                if (!metadataKeys.Add(file.FileKey))
                {
                    return Error.Validation($"Duplicate file key '{file.FileKey}' was provided.");
                }

                if (!uploadedFiles.TryGetValue(file.FileKey, out var uploadedFile))
                {
                    return Error.Validation($"Uploaded file was not found for key '{file.FileKey}'.");
                }

                var normalizedMetadataName = Path.GetFileName(file.FileName.Trim());
                var normalizedUploadedName = Path.GetFileName(uploadedFile.FileName.Trim());
                if (!string.Equals(normalizedMetadataName, normalizedUploadedName, StringComparison.OrdinalIgnoreCase))
                {
                    return Error.Validation($"Metadata file name '{file.FileName}' does not match uploaded file '{uploadedFile.FileName}'.");
                }
            }
        }

        var unreferencedKeys = uploadedFiles.Keys
            .Where(key => !metadataKeys.Contains(key))
            .ToList();
        if (unreferencedKeys.Count > 0)
        {
            return Error.Validation($"Uploaded files were provided without matching metadata: {string.Join(", ", unreferencedKeys)}.");
        }

        return null;
    }

    private static TitleResearchRequestViewModel MapToDetailViewModel(
        TitleResearchRequest entity,
        bool includeLogs)
    {
        var requestFiles = entity.TitleResearchRequestSets
            .SelectMany(x => x.TitleResearchRequestSetFiles)
            .ToList();

        return new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Status = entity.Status,
            RunbookUrl = IsRunbookReady(requestFiles)
                ? string.Format(RequestRunbookPathFormat, entity.Id)
                : null,
            CompletedFileCount = CountCompletedFiles(requestFiles),
            FailedFileCount = CountFailedFiles(requestFiles),
            CreatedUtc = entity.CreatedUtc,
            CreatedBy = entity.CreatedBy,
            ModifiedUtc = entity.ModifiedUtc,
            ModifiedBy = entity.ModifiedBy,
            ProcessingStartedUtc = entity.ProcessingStartedUtc,
            ProcessingCompletedUtc = entity.ProcessingCompletedUtc,
            RequestSets = entity.TitleResearchRequestSets
                .OrderBy(x => x.Id)
                .Select(x => MapToSetViewModel(x, includeLogs))
                .ToList()
        };
    }

    private static TitleResearchRequestSetViewModel MapToSetViewModel(
        TitleResearchRequestSet entity,
        bool includeLogs)
    {
        var files = entity.TitleResearchRequestSetFiles
            .OrderBy(f => f.Id)
            .Select(f => MapToFileViewModel(entity.RequestId, f, includeLogs))
            .ToList();
        var activeFiles = entity.TitleResearchRequestSetFiles.Where(f => !f.IsDeleted).ToList();

        return new TitleResearchRequestSetViewModel
        {
            Id = entity.Id,
            Name = entity.Name,
            Status = entity.Status,
            OutputUrl = IsRunbookReady(entity.TitleResearchRequestSetFiles)
                ? string.Format(SetRunbookPathFormat, entity.RequestId, entity.Id)
                : null,
            CompletedFileCount = CountCompletedFiles(activeFiles),
            FailedFileCount = CountFailedFiles(activeFiles),
            CreatedUtc = entity.CreatedUtc,
            CreatedBy = entity.CreatedBy,
            ModifiedUtc = entity.ModifiedUtc,
            ModifiedBy = entity.ModifiedBy,
            ProcessingStartedUtc = entity.ProcessingStartedUtc,
            ProcessingCompletedUtc = entity.ProcessingCompletedUtc,
            ReviewStatus = GetSetReviewStatus(entity.TitleResearchRequestSetFiles),
            ReviewedFileCount = entity.TitleResearchRequestSetFiles.Count(IsReviewedFile),
            ReviewableFileCount = entity.TitleResearchRequestSetFiles.Count(CanReview),
            Files = files
        };
    }

    private static TitleResearchRequestFileViewModel MapToFileViewModel(
        int requestId,
        TitleResearchRequestSetFile entity,
        bool includeLogs = true)
    {
        var failure = string.Equals(entity.Status, FailedStatus, StringComparison.OrdinalIgnoreCase)
            ? TitleResearchFailureClassifier.Classify(entity.Log)
            : null;

        return new TitleResearchRequestFileViewModel
        {
            Id = entity.Id,
            RequestSetId = entity.RequestSetId,
            FileName = entity.FileName,
            FileType = entity.FileType,
            FileSize = entity.FileSize,
            Status = entity.Status,
            CreatedUtc = entity.CreatedUtc,
            CreatedBy = entity.CreatedBy,
            ModifiedUtc = entity.ModifiedUtc,
            ModifiedBy = entity.ModifiedBy,
            ProcessingStartedUtc = entity.ProcessingStartedUtc,
            ProcessingCompletedUtc = entity.ProcessingCompletedUtc,
            DownloadUrl = string.Format(DownloadPathFormat, requestId, entity.Id),
            ReviewStatus = entity.ReviewStatus,
            ReviewedUtc = entity.ReviewedUtc,
            ReviewedBy = entity.ReviewedBy,
            Log = includeLogs ? entity.Log : null,
            FailureCode = failure?.FailureCode,
            FailureSummary = failure?.FailureSummary,
            HasCorrections = !string.IsNullOrWhiteSpace(entity.CorrectedResponse),
            CanReview = CanReview(entity)
        };
    }

    private static string GetSetReviewStatus(IEnumerable<TitleResearchRequestSetFile> files)
    {
        var reviewableFiles = files.Where(CanReview).ToList();
        if (reviewableFiles.Count == 0)
        {
            return ReviewPendingStatus;
        }

        if (reviewableFiles.All(IsReviewedFile))
        {
            return ReviewReviewedStatus;
        }

        if (reviewableFiles.Any(file =>
            string.Equals(file.ReviewStatus, ReviewInProgressStatus, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(file.ReviewStatus, ReviewReviewedStatus, StringComparison.OrdinalIgnoreCase) ||
            !string.IsNullOrWhiteSpace(file.CorrectedResponse)))
        {
            return ReviewInProgressStatus;
        }

        return ReviewPendingStatus;
    }

    private static bool IsReviewedFile(TitleResearchRequestSetFile file)
        => CanReview(file) && string.Equals(file.ReviewStatus, ReviewReviewedStatus, StringComparison.OrdinalIgnoreCase);

    private static bool AreAllFilesReviewed(IEnumerable<TitleResearchRequestSetFile> files)
        => IsRunbookReady(files);

    private static bool IsRunbookReady(IEnumerable<TitleResearchRequestSetFile> files)
    {
        var allFiles = files.ToList();
        var reviewableFiles = allFiles.Where(CanReview).ToList();
        return reviewableFiles.Count > 0
            && reviewableFiles.All(IsReviewedFile)
            && allFiles.All(file => IsReviewedFile(file) || IsFailedFile(file));
    }

    private static bool CanReview(TitleResearchRequestSetFile file)
        => string.Equals(file.Status, CompletedStatus, StringComparison.OrdinalIgnoreCase) && TryDeserializeExtraction(file.Response, out _);

    private static bool IsFailedFile(TitleResearchRequestSetFile file)
        => string.Equals(file.Status, FailedStatus, StringComparison.OrdinalIgnoreCase);

    private static Result<TitleResearchExtractionResponse> GetOriginalExtraction(TitleResearchRequestSetFile file)
    {
        if (!string.Equals(file.Status, CompletedStatus, StringComparison.OrdinalIgnoreCase))
        {
            return Error.Validation("Only completed files can be reviewed.");
        }

        if (TryDeserializeExtraction(file.Response, out var extraction))
        {
            return extraction!;
        }

        return Error.Validation("The original extraction payload is not available for review.");
    }

    private static Error? TryGetCorrectedExtraction(TitleResearchRequestSetFile file, out TitleResearchExtractionResponse? extraction)
    {
        extraction = null;
        if (string.IsNullOrWhiteSpace(file.CorrectedResponse))
        {
            return null;
        }

        if (TryDeserializeExtraction(file.CorrectedResponse, out extraction))
        {
            return null;
        }

        extraction = null;
        return Error.Validation("The corrected extraction payload is invalid.");
    }

    private static Result<TitleResearchExtractionResponse> GetEffectiveExtraction(TitleResearchRequestSetFile file)
    {
        var correctedError = TryGetCorrectedExtraction(file, out var correctedExtraction);
        if (correctedError is not null)
        {
            return Result.Failure<TitleResearchExtractionResponse>(correctedError);
        }

        if (correctedExtraction is not null)
        {
            return correctedExtraction;
        }

        return GetOriginalExtraction(file);
    }

    private static Result<TitleResearchFileReviewViewModel> CreateReviewViewModel(TitleResearchRequestSetFile fileEntity)
    {
        var original = GetOriginalExtraction(fileEntity);
        if (original.IsFailure)
        {
            return Result.Failure<TitleResearchFileReviewViewModel>(original.Error);
        }

        var correctedError = TryGetCorrectedExtraction(fileEntity, out var correctedExtraction);
        if (correctedError is not null)
        {
            return Result.Failure<TitleResearchFileReviewViewModel>(correctedError);
        }

        return new TitleResearchFileReviewViewModel
        {
            RequestId = fileEntity.RequestSet.RequestId,
            RequestSetId = fileEntity.RequestSetId,
            RequestSet = MapToSetViewModel(fileEntity.RequestSet, true),
            File = MapToFileViewModel(fileEntity.RequestSet.RequestId, fileEntity),
            OriginalExtraction = original.Value,
            CorrectedExtraction = correctedExtraction,
            EffectiveExtraction = correctedExtraction ?? original.Value
        };
    }

    private static bool TryDeserializeExtraction(string? json, out TitleResearchExtractionResponse? extraction)
    {
        extraction = null;
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        try
        {
            extraction = JsonSerializer.Deserialize<TitleResearchExtractionResponse>(json, JsonOptions);
        }
        catch (JsonException)
        {
            extraction = null;
            return false;
        }

        return extraction is not null && extraction.Records is not null;
    }

    private static Result<TitleResearchExtractionResponse> NormalizeExtraction(
        TitleResearchExtractionResponse extraction,
        string? schemaVersion,
        string? parcelId)
    {
        var normalizedRecords = new List<TitleResearchRecord>(extraction.Records.Count);

        foreach (var record in extraction.Records)
        {
            var normalizedRecord = NormalizeRecord(record);
            if (normalizedRecord.IsFailure)
            {
                return Result.Failure<TitleResearchExtractionResponse>(normalizedRecord.Error);
            }

            normalizedRecords.Add(normalizedRecord.Value);
        }

        return new TitleResearchExtractionResponse
        {
            SchemaVersion = schemaVersion,
            ParcelId = parcelId,
            Records = normalizedRecords
        };
    }

    private static Result<TitleResearchRecord> NormalizeRecord(TitleResearchRecord record)
    {
        var book = NormalizeValue(record.Book);
        if (book is not null && !DigitsOnlyRegex.IsMatch(book))
        {
            return Error.Validation("Book must contain only digits.");
        }

        var page = NormalizeValue(record.Page);
        if (page is not null && !DigitsOnlyRegex.IsMatch(page))
        {
            return Error.Validation("Page must contain only digits.");
        }

        var documentDate = NormalizeValue(record.DocumentDate);
        if (documentDate is not null && !IsoDateRegex.IsMatch(documentDate))
        {
            return Error.Validation("Document date must use YYYY-MM-DD format.");
        }

        var filingDate = NormalizeValue(record.FilingDate);
        if (filingDate is not null && !IsoDateRegex.IsMatch(filingDate))
        {
            return Error.Validation("Filing date must use YYYY-MM-DD format.");
        }

        var fieldBoundingBoxes = NormalizeFieldBoundingBoxes(record.FieldBoundingBoxes);
        if (fieldBoundingBoxes.IsFailure)
        {
            return Result.Failure<TitleResearchRecord>(fieldBoundingBoxes.Error);
        }

        return new TitleResearchRecord
        {
            Instrument = NormalizeValue(record.Instrument),
            Book = book,
            Page = page,
            Reception = NormalizeValue(record.Reception),
            DocumentDate = documentDate,
            FilingDate = filingDate,
            Grantor = NormalizeValue(record.Grantor),
            Grantee = NormalizeValue(record.Grantee),
            LegalDescription = NormalizeValue(record.LegalDescription),
            Comments = NormalizeValue(record.Comments),
            FieldBoundingBoxes = fieldBoundingBoxes.Value
        };
    }

    private static Result<Dictionary<string, TitleResearchBoundingBox?>?> NormalizeFieldBoundingBoxes(
        Dictionary<string, TitleResearchBoundingBox?>? fieldBoundingBoxes)
    {
        if (fieldBoundingBoxes is null)
        {
            return Result.Success<Dictionary<string, TitleResearchBoundingBox?>?>(null);
        }

        var normalized = new Dictionary<string, TitleResearchBoundingBox?>(StringComparer.OrdinalIgnoreCase);
        foreach (var field in EditableFields)
        {
            if (!fieldBoundingBoxes.TryGetValue(field, out var box))
            {
                continue;
            }

            if (box is null)
            {
                normalized[field] = null;
                continue;
            }

            if (box.Page <= 0)
            {
                return Error.Validation($"Bounding box page for '{field}' must be greater than 0.");
            }

            normalized[field] = new TitleResearchBoundingBox
            {
                Page = box.Page,
                X = ClampNormalizedValue(box.X),
                Y = ClampNormalizedValue(box.Y),
                Width = ClampNormalizedValue(box.Width),
                Height = ClampNormalizedValue(box.Height),
                X1 = ClampNormalizedValue(box.X1),
                Y1 = ClampNormalizedValue(box.Y1),
                X2 = ClampNormalizedValue(box.X2),
                Y2 = ClampNormalizedValue(box.Y2)
            };
        }

        return normalized;
    }

    private static double ClampNormalizedValue(double value)
        => Math.Clamp(value, 0, 1);

    private static double? ClampNormalizedValue(double? value)
        => value is null ? null : ClampNormalizedValue(value.Value);

    private static string? NormalizeValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim();
    }

    private static TitleResearchExtractionResponse BuildAggregateExtraction(IEnumerable<TitleResearchRequestSetFile> files)
    {
        var effectiveExtractions = files
            .Where(CanReview)
            .Select(GetEffectiveExtraction)
            .Where(result => result.IsSuccess)
            .Select(result => result.Value)
            .ToList();

        return new TitleResearchExtractionResponse
        {
            SchemaVersion = effectiveExtractions.Select(x => x.SchemaVersion).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
            ParcelId = effectiveExtractions.Select(x => x.ParcelId).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
            Records = effectiveExtractions.SelectMany(x => x.Records).ToList()
        };
    }

    private static string GetSetRunbookBlobPath(int requestId, int requestSetId)
        => string.Format(SetRunbookBlobPathFormat, requestId, requestSetId);

    private static string BuildRequestFileBlobPath(int requestId, int requestSetId, int fileIndex, string fileName)
        => $"{requestId}/{requestSetId}/{fileIndex + 1:D4}-{fileName}";

    private static string GetBlobPath(TitleResearchRequestSetFile file, int requestId, int requestSetId)
    {
        if (Uri.TryCreate(file.FileUrl, UriKind.Absolute, out var absoluteUri))
        {
            return $"{requestId}/{requestSetId}/{absoluteUri.Segments.Last().TrimEnd('/')}";
        }

        return file.FileUrl.TrimStart('/');
    }

    private static string GetAggregateStatus(IEnumerable<TitleResearchRequestSetFile> files)
    {
        var statuses = files.Select(x => x.Status).ToList();
        if (statuses.Count == 0)
        {
            return FailedStatus;
        }

        if (statuses.Any(status => string.Equals(status, FailedStatus, StringComparison.OrdinalIgnoreCase)))
        {
            return FailedStatus;
        }

        return statuses.All(status => string.Equals(status, CompletedStatus, StringComparison.OrdinalIgnoreCase))
            ? CompletedStatus
            : ProcessingStatus;
    }

    private static string GetAggregateStatus(IEnumerable<TitleResearchRequestSet> sets)
    {
        var statuses = sets.Select(x => x.Status).ToList();
        if (statuses.Count == 0)
        {
            return FailedStatus;
        }

        if (statuses.Any(status => string.Equals(status, FailedStatus, StringComparison.OrdinalIgnoreCase)))
        {
            return FailedStatus;
        }

        return statuses.All(status => string.Equals(status, CompletedStatus, StringComparison.OrdinalIgnoreCase))
            ? CompletedStatus
            : ProcessingStatus;
    }

    private static int CountCompletedFiles(IEnumerable<TitleResearchRequestSetFile> files)
        => files.Count(file => !file.IsDeleted && string.Equals(file.Status, CompletedStatus, StringComparison.OrdinalIgnoreCase));

    private static int CountFailedFiles(IEnumerable<TitleResearchRequestSetFile> files)
        => files.Count(file => !file.IsDeleted && string.Equals(file.Status, FailedStatus, StringComparison.OrdinalIgnoreCase));
}
