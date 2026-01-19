using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services
{
    public class DueDiligenceServicesService : IDueDiligenceServicesService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public DueDiligenceServicesService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<List<DueDiligenceService>> GetAllServicesAsync()
            => await _dbContext.DueDiligenceServices
                .AsNoTracking()
                .Include(s => s.DueDiligenceServiceOptions.Where(x => !x.IsDeleted))
                .Include(s => s.DueDiligenceServiceOutputs.Where(x => !x.IsDeleted))
                .Include(s => s.DueDiligenceServiceOutputOptions.Where(x => !x.IsDeleted))
                .Where(s => !s.IsDeleted)
                .OrderBy(s => s.Name)
                .ToListAsync();

        public async Task<DueDiligenceService?> GetServiceByIdAsync(int id)
            => await _dbContext.DueDiligenceServices
                .AsNoTracking()
                .Include(s => s.DueDiligenceServiceOptions.Where(x => !x.IsDeleted))
                .Include(s => s.DueDiligenceServiceOutputs.Where(x => !x.IsDeleted))
                .Include(s => s.DueDiligenceServiceOutputOptions.Where(x => !x.IsDeleted))
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

        public async Task<DueDiligenceService?> CreateServiceAsync(DueDiligenceServiceSubmission submission)
        {
            var code = submission.Code.Trim();
            var name = submission.Name.Trim();
            var description = submission.Description.Trim();

            if (string.IsNullOrWhiteSpace(code))
                throw new ArgumentException("Code is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Description is required.", nameof(submission));

            var exists = await _dbContext.DueDiligenceServices.AnyAsync(s => s.Code == code && !s.IsDeleted);

            if (exists)
                return null;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var entity = new DueDiligenceService
            {
                Code = code,
                Name = name,
                Description = description,
                IsActive = submission.IsActive
            };

            _dbContext.DueDiligenceServices.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }

        public async Task<DueDiligenceServiceOption?> CreateServiceOptionAsync(int serviceId, DueDiligenceServiceOptionSubmission submission)
        {
            var service = await _dbContext.DueDiligenceServices.FirstOrDefaultAsync(s => s.Id == serviceId && !s.IsDeleted);

            if (service == null)
                return null;

            var typeCode = submission.TypeCode.Trim();
            var code = submission.Code.Trim();
            var name = submission.Name.Trim();
            var defaultValue = submission.DefaultValue.Trim();

            if (string.IsNullOrWhiteSpace(typeCode))
                throw new ArgumentException("TypeCode is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(code))
                throw new ArgumentException("Code is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(defaultValue))
                throw new ArgumentException("DefaultValue is required.", nameof(submission));

            var exists = await _dbContext.DueDiligenceServiceOptions.AnyAsync(o => o.ServiceId == serviceId && o.Code == code && !o.IsDeleted);

            if (exists)
                return null;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var entity = new DueDiligenceServiceOption
            {
                ServiceId = serviceId,
                TypeCode = typeCode,
                Code = code,
                Name = name,
                DefaultValue = defaultValue,
                IsActive = submission.IsActive
            };

            _dbContext.DueDiligenceServiceOptions.Add(entity);
            await _dbContext.SaveChangesAsync();
            return entity;
        }
    }
}
