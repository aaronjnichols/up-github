using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DueDiligenceSchema;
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
                .Include(r => r.PromptProfile)
                .AsNoTracking()
                .Where(r => !r.IsDeleted)
                .OrderByDescending(r => r.CreatedUtc)
                .ToListAsync();

        public async Task<List<DueDiligenceReportRequest>> GetRecentAsync(long createdFromUtc, string? createdBy = null)
        {
            var query = _dbContext.DueDiligenceReportRequests
                .Include(r => r.DueDiligenceReportRequestFiles)
                .Include(r => r.PromptProfile)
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
                .Include(r => r.PromptProfile)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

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
            var promptProfile = submission.IncludeReport
                ? await ResolvePromptProfileAsync(submission.PromptProfileId)
                : null;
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
                    PromptProfileId = promptProfile?.Id,
                    Status = "PENDING",
                    CreatedUtc = now,
                    CreatedBy = currentUser,
                    ModifiedUtc = now,
                    ModifiedBy = currentUser,
                    IsDeleted = false
                };

                foreach (var fileSub in submission.Files)
                {
                    var fileEntity = new DueDiligenceReportRequestFile
                    {
                        FileName = fileSub.FileName.Trim(),
                        FileType = fileSub.FileType.Trim(),
                        FileSize = fileSub.FileSize,
                        FileUrl = fileSub.FileUrl.Trim(),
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

        private async Task<DueDiligenceReportPromptProfile> ResolvePromptProfileAsync(int? promptProfileId)
        {
            var query = _dbContext.DueDiligenceReportPromptProfiles
                .Include(x => x.DueDiligencePrompts.Where(prompt => !prompt.IsDeleted))
                .Where(x => !x.IsDeleted && x.IsActive);

            DueDiligenceReportPromptProfile? profile;
            if (promptProfileId.HasValue)
            {
                profile = await query.FirstOrDefaultAsync(x => x.Id == promptProfileId.Value);
            }
            else
            {
                profile = await query.FirstOrDefaultAsync(x => x.Code == "DEFAULT")
                    ?? await query.OrderBy(x => x.Name).FirstOrDefaultAsync();
            }

            if (profile is null)
            {
                throw new ArgumentException("A valid report prompt profile is required when IncludeReport is enabled.");
            }

            var promptTypes = profile.DueDiligencePrompts
                .Where(x => !x.IsDeleted && !string.IsNullOrWhiteSpace(x.Prompt))
                .Select(x => x.PromptType.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var missingPromptTypes = DueDiligenceReportPromptProfilesService.RequiredPromptTypes
                .Where(promptType => !promptTypes.Contains(promptType))
                .ToList();

            if (missingPromptTypes.Count > 0)
            {
                throw new ArgumentException($"Report prompt profile '{profile.Name}' is missing required prompts: {string.Join(", ", missingPromptTypes)}.");
            }

            return profile;
        }
    }
}
