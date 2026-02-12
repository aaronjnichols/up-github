using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services
{
    public class DueDiligenceServiceOutputsService : IDueDiligenceServiceOutputsService
    {
        private readonly UnifiedPlatformDataContext _dbContext;
        private readonly ICurrentUserService _currentUserService;

        public DueDiligenceServiceOutputsService(UnifiedPlatformDataContext dbContext, ICurrentUserService currentUserService)
        {
            _dbContext = dbContext;
            _currentUserService = currentUserService;
        }

        public async Task<List<DueDiligenceServiceOutput>> GetOutputsByServiceIdAsync(int serviceId)
            => await _dbContext.DueDiligenceServiceOutputs
                .AsNoTracking()
                .Where(o => o.ServiceId == serviceId && !o.IsDeleted)
                .OrderBy(o => o.Name)
                .ToListAsync();

        public async Task<DueDiligenceServiceOutput?> CreateOutputAsync(int serviceId, DueDiligenceServiceOutputSubmission submission)
        {
            var serviceExists = await _dbContext.DueDiligenceServices.AnyAsync(s => s.Id == serviceId && !s.IsDeleted);
            if (!serviceExists)
            {
                return null;
            }

            var code = submission.Code.Trim();
            var name = submission.Name.Trim();

            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Code is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Name is required.", nameof(submission));
            }

            var exists = await _dbContext.DueDiligenceServiceOutputs.AnyAsync(o => o.ServiceId == serviceId && o.Code == code && !o.IsDeleted);
            if (exists)
            {
                return null;
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DueDiligenceServiceOutput
            {
                ServiceId = serviceId,
                Code = code,
                Name = name,
                IsActive = submission.IsActive,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser,
                IsDeleted = false
            };

            _dbContext.DueDiligenceServiceOutputs.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<List<DueDiligenceServiceOutputOption>> GetOptionsByOutputIdAsync(int outputId)
            => await _dbContext.DueDiligenceServiceOutputOptions
                .AsNoTracking()
                .Where(o => o.ServiceOutputId == outputId && !o.IsDeleted)
                .OrderBy(o => o.Name)
                .ToListAsync();

        public async Task<DueDiligenceServiceOutputOption?> CreateOptionAsync(int outputId, DueDiligenceServiceOutputOptionSubmission submission)
        {
            var outputExists = await _dbContext.DueDiligenceServiceOutputs.AnyAsync(s => s.Id == outputId && !s.IsDeleted);
            if (!outputExists)
            {
                return null;
            }

            var typeCode = submission.TypeCode.Trim();
            var code = submission.Code.Trim();
            var name = submission.Name.Trim();
            var defaultValue = submission.DefaultValue.Trim();

            if (string.IsNullOrWhiteSpace(typeCode))
            {
                throw new ArgumentException("TypeCode is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(code))
            {
                throw new ArgumentException("Code is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("Name is required.", nameof(submission));
            }

            if (string.IsNullOrWhiteSpace(defaultValue))
            {
                throw new ArgumentException("DefaultValue is required.", nameof(submission));
            }

            var exists = await _dbContext.DueDiligenceServiceOutputOptions.AnyAsync(o => o.ServiceOutputId == outputId && o.Code == code && !o.IsDeleted);
            if (exists)
            {
                return null;
            }

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            var currentUser = _currentUserService.GetCurrentUser();

            var entity = new DueDiligenceServiceOutputOption
            {
                ServiceOutputId = outputId,
                TypeCode = typeCode,
                Code = code,
                Name = name,
                DefaultValue = defaultValue,
                IsActive = submission.IsActive,
                CreatedUtc = now,
                CreatedBy = currentUser,
                ModifiedUtc = now,
                ModifiedBy = currentUser,
                IsDeleted = false
            };

            _dbContext.DueDiligenceServiceOutputOptions.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }
    }
}
