using Microsoft.AspNetCore.Http;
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
    ITitleResearchBlobStorage blobStorage) : ITitleResearchRequestsService
{
    private const string PendingStatus = "PENDING";
    private const string DownloadPathFormat = "/titleresearch/requests/{0}/files/{1}/download";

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

                foreach (var fileSubmission in setSubmission.Files)
                {
                    var uploadedFile = uploadedFiles[fileSubmission.FileKey];
                    var normalizedFileName = Path.GetFileName(fileSubmission.FileName.Trim());
                    var blobPath = $"{requestEntity.Id}/{setEntity.Id}/{normalizedFileName}";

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

        return MapToDetailViewModel(entity);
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

        var stream = await blobStorage.OpenReadAsync(GetContainerName(), fileEntity.FileUrl, cancellationToken);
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

    private static TitleResearchRequestViewModel MapToDetailViewModel(TitleResearchRequest entity)
        => new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Status = entity.Status,
            CreatedUtc = entity.CreatedUtc,
            CreatedBy = entity.CreatedBy,
            ModifiedUtc = entity.ModifiedUtc,
            ModifiedBy = entity.ModifiedBy,
            ProcessingStartedUtc = entity.ProcessingStartedUtc,
            ProcessingCompletedUtc = entity.ProcessingCompletedUtc,
            RequestSets = entity.TitleResearchRequestSets
                .OrderBy(x => x.Id)
                .Select(x => new TitleResearchRequestSetViewModel
                {
                    Id = x.Id,
                    Name = x.Name,
                    Status = x.Status,
                    OutputUrl = x.OutputUrl,
                    CreatedUtc = x.CreatedUtc,
                    CreatedBy = x.CreatedBy,
                    ModifiedUtc = x.ModifiedUtc,
                    ModifiedBy = x.ModifiedBy,
                    ProcessingStartedUtc = x.ProcessingStartedUtc,
                    ProcessingCompletedUtc = x.ProcessingCompletedUtc,
                    Files = x.TitleResearchRequestSetFiles
                        .OrderBy(f => f.Id)
                        .Select(f => new TitleResearchRequestFileViewModel
                        {
                            Id = f.Id,
                            RequestSetId = f.RequestSetId,
                            FileName = f.FileName,
                            FileType = f.FileType,
                            FileSize = f.FileSize,
                            Status = f.Status,
                            CreatedUtc = f.CreatedUtc,
                            CreatedBy = f.CreatedBy,
                            ModifiedUtc = f.ModifiedUtc,
                            ModifiedBy = f.ModifiedBy,
                            ProcessingStartedUtc = f.ProcessingStartedUtc,
                            ProcessingCompletedUtc = f.ProcessingCompletedUtc,
                            DownloadUrl = string.Format(DownloadPathFormat, entity.Id, f.Id)
                        })
                        .ToList()
                })
                .ToList()
        };
}
