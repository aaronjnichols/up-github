using Microsoft.EntityFrameworkCore;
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
                .AsNoTracking()
                .Where(r => !r.IsDeleted)
                .OrderByDescending(r => r.CreatedUtc)
                .ToListAsync();

        public async Task<DueDiligenceReportRequest?> GetByIdAsync(int id)
            => await _dbContext.DueDiligenceReportRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id && !r.IsDeleted);

        public async Task<DueDiligenceReportRequest> CreateAsync(DueDiligenceReportRequestSubmission submission)
        {
            var fileName = submission.FileName.Trim();
            var fileType = submission.FileType.Trim();
            var fileUrl = submission.FileUrl.Trim();
            var projectName = submission.ProjectName.Trim();
            var projectNumber = submission.ProjectNumber.Trim();
            var companyName = submission.CompanyName.Trim();
            var drawnBy = submission.DrawnBy.Trim();
            var logoUrl = submission.LogoUrl.Trim();

            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("FileName is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(fileType))
            {
                throw new ArgumentException("FileType is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(fileUrl))
            {
                throw new ArgumentException("FileUrl is required.", nameof(submission));
            }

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

            if (string.IsNullOrWhiteSpace(logoUrl))
            {
                throw new ArgumentException("LogoUrl is required.", nameof(submission));
            }

            if (submission.FileSize < 0)
            {
                throw new ArgumentException("FileSize must be >= 0.", nameof(submission));
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DueDiligenceReportRequest
            {
                FileName = fileName,
                FileType = fileType,
                FileSize = submission.FileSize,
                FileUrl = fileUrl,
                ProjectName = projectName,
                ProjectNumber = projectNumber,
                CompanyName = companyName,
                DrawnBy = drawnBy,
                LogoUrl = logoUrl,
                MapScale = submission.MapScale,
                IncludeReport = submission.IncludeReport,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser,
                IsDeleted = false
            };

            _dbContext.DueDiligenceReportRequests.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }
    }
}
