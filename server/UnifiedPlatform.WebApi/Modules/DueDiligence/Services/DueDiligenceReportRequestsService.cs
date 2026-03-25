using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.Models.dboSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services
{
    public class DueDiligenceReportRequestsService : IDueDiligenceReportRequestsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public DueDiligenceReportRequestsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DueDiligenceReportRequest>> GetAllAsync()
            => await _dbContext.DueDiligenceReportRequests
                .Include(r => r.DueDiligenceReportRequestFiles)
                .Include(r => r.DueDiligenceReportRequestOutputs)
                .AsNoTracking()
                .Where(r => !r.IsDeleted)
                .OrderByDescending(r => r.CreatedUtc)
                .ToListAsync();

        public async Task<List<DueDiligenceReportRequest>> GetRecentAsync(long createdFromUtc, string? createdBy = null)
        {
            var query = _dbContext.DueDiligenceReportRequests
                .Include(r => r.DueDiligenceReportRequestFiles)
                .Include(r => r.DueDiligenceReportRequestOutputs)
                .AsNoTracking()
                .Where(r => !r.IsDeleted && r.CreatedUtc >= createdFromUtc);

            if (!string.IsNullOrWhiteSpace(createdBy))
            {
                query = query.Where(r => r.CreatedBy == createdBy);
            }

            return await query
                .OrderByDescending(r => r.CreatedUtc)
                .ToListAsync();
        }

        public async Task<DueDiligenceReportRequest?> GetByIdAsync(int id)
            => await _dbContext.DueDiligenceReportRequests
                .Include(r => r.DueDiligenceReportRequestFiles)
                .Include(r => r.DueDiligenceReportRequestOutputs)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

        public async Task<DueDiligenceReportRequest?> GetVisibleByIdAsync(int id, string username, bool isAdmin)
        {
            var item = await GetByIdAsync(id);

            if (item is null)
            {
                return null;
            }

            return isAdmin || string.Equals(item.CreatedBy, username, StringComparison.OrdinalIgnoreCase)
                ? item
                : null;
        }

        public async Task<DueDiligenceReportRequest> CreateAsync(DueDiligenceReportRequestSubmission submission)
        {
            var projectName = submission.ProjectName.Trim().ToUpperInvariant();
            var projectNumber = submission.ProjectNumber.Trim();
            var companyName = submission.CompanyName.Trim();
            var drawnBy = submission.DrawnBy.Trim().ToUpperInvariant();
            var logoUrl = submission.LogoUrl?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(projectName))
            {
                throw new ArgumentException("ProjectName is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(projectNumber))
            {
                throw new ArgumentException("ProjectNumber is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(companyName))
            {
                throw new ArgumentException("CompanyName is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(drawnBy))
            {
                throw new ArgumentException("DrawnBy is required.", nameof(submission));
            }

            if (submission.Files == null || submission.Files.Count == 0)
            {
                throw new ArgumentException("At least one file is required.", nameof(submission));
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();
            IDbContextTransaction? transaction = null;
            if (_dbContext.Database.IsRelational())
            {
                transaction = await _dbContext.Database.BeginTransactionAsync();
            }
            try
            {
                var entity = new DueDiligenceReportRequest
                {
                    ProjectName = projectName,
                    ProjectNumber = projectNumber,
                    CompanyName = companyName,
                    DrawnBy = drawnBy,
                    LogoUrl = logoUrl,
                    MapScale = submission.MapScale,
                    IncludeReport = submission.IncludeReport,
                    Status = "PENDING",
                    CreatedUtc = now,
                    CreatedBy = currentUser,
                    ModifiedUtc = now,
                    ModifiedBy = currentUser,
                    IsDeleted = false
                };

                foreach (var fileSub in submission.Files)
                {
                    var fileUrl = NormalizeFileUrl(fileSub.FileUrl);
                    var attachment = await _dbContext.FileAttachments
                        .AsNoTracking()
                        .FirstOrDefaultAsync(file => file.AzureUri == fileUrl);

                    if (attachment is null)
                    {
                        throw new ArgumentException("File URL must reference a portal-managed uploaded AOI attachment.", nameof(submission));
                    }

                    var fileName = NormalizeFileName(fileSub.FileName);
                    var fileEntity = new DueDiligenceReportRequestFile
                    {
                        FileName = fileName,
                        FileType = fileSub.FileType.Trim(),
                        FileSize = fileSub.FileSize,
                        FileUrl = attachment.AzureUri,
                        CreatedUtc = now,
                        CreatedBy = currentUser,
                        ModifiedUtc = now,
                        ModifiedBy = currentUser,
                        IsDeleted = false
                    };

                    if (string.IsNullOrWhiteSpace(fileEntity.FileName)) throw new ArgumentException("File name is required.");
                    if (string.IsNullOrWhiteSpace(fileEntity.FileType)) throw new ArgumentException("File type is required.");
                    if (string.IsNullOrWhiteSpace(fileEntity.FileUrl)) throw new ArgumentException("File URL is required.");
                    if (fileEntity.FileSize < 0) throw new ArgumentException("File size must be >= 0.");

                    entity.DueDiligenceReportRequestFiles.Add(fileEntity);
                }

                _dbContext.DueDiligenceReportRequests.Add(entity);
                await _dbContext.SaveChangesAsync();

                if (submission.Services != null && submission.Services.Count > 0)
                {
                    var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

                    foreach (var serviceSub in submission.Services)
                    {
                        var serviceEntity = new DueDiligenceReportRequestService
                        {
                            ReportRequestId = entity.Id,
                            ServiceId = serviceSub.ServiceId,
                            ServiceOptionsJson = serviceSub.Options != null ? JsonSerializer.Serialize(serviceSub.Options, jsonOptions) : null,
                            SelectedOutputsJson = serviceSub.SelectedOutputs != null ? JsonSerializer.Serialize(serviceSub.SelectedOutputs, jsonOptions) : null,
                            Status = "PENDING",
                            CreatedUtc = now,
                            CreatedBy = currentUser,
                            ModifiedUtc = now,
                            ModifiedBy = currentUser,
                            IsDeleted = false
                        };
                        _dbContext.DueDiligenceReportRequestServices.Add(serviceEntity);
                    }
                    await _dbContext.SaveChangesAsync();
                }

                if (transaction != null)
                {
                    await transaction.CommitAsync();
                }

                return entity;
            }
            finally
            {
                if (transaction != null)
                {
                    await transaction.DisposeAsync();
                }
            }
        }

        private static string NormalizeFileUrl(string fileUrl)
        {
            var normalized = fileUrl?.Trim() ?? string.Empty;
            return normalized.TrimEnd('/');
        }

        private static string NormalizeFileName(string fileName)
        {
            var normalized = Path.GetFileName((fileName?.Trim() ?? string.Empty));
            if (string.IsNullOrWhiteSpace(normalized) || normalized is "." or "..")
            {
                throw new ArgumentException("File name is required.");
            }

            return normalized;
        }
    }
}
