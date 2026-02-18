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
                    .ThenInclude(o => o.DueDiligenceServiceOutputOptions.Where(x => !x.IsDeleted))
                .Where(s => !s.IsDeleted)
                .OrderBy(s => s.Name)
                .ToListAsync();

        public async Task<DueDiligenceService?> GetServiceByIdAsync(int id)
            => await _dbContext.DueDiligenceServices
                .AsNoTracking()
                .Include(s => s.DueDiligenceServiceOptions.Where(x => !x.IsDeleted))
                .Include(s => s.DueDiligenceServiceOutputs.Where(x => !x.IsDeleted))
                    .ThenInclude(o => o.DueDiligenceServiceOutputOptions.Where(x => !x.IsDeleted))
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

        public async Task<DueDiligenceService?> CreateServiceAsync(DueDiligenceServiceSubmission submission)
        {
            if (submission == null) return null;

            var code = (submission.Code ?? string.Empty).Trim();
            var name = (submission.Name ?? string.Empty).Trim();
            var description = (submission.Description ?? string.Empty).Trim();
            var baseUrl = (submission.BaseUrl ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(code))
                throw new ArgumentException("Code is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Description is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new ArgumentException("BaseUrl is required.", nameof(submission));

            var exists = await _dbContext.DueDiligenceServices.AnyAsync(s => s.Code == code && !s.IsDeleted);

            if (exists)
                return null;

            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var entity = new DueDiligenceService
            {
                Code = code,
                Name = name,
                Description = description,
                BaseUrl = baseUrl,
                IsActive = submission.IsActive,
                DueDiligenceServiceOptions = submission.Options.Select(o => new DueDiligenceServiceOption
                {
                    TypeCode = (o.TypeCode ?? string.Empty).Trim(),
                    Code = (o.Code ?? string.Empty).Trim(),
                    Name = (o.Name ?? string.Empty).Trim(),
                    DefaultValue = (o.DefaultValue ?? string.Empty).Trim(),
                    Metadata = o.Metadata,
                    IsActive = true
                }).ToList(),
                DueDiligenceServiceOutputs = submission.Outputs.Select(o => new DueDiligenceServiceOutput
                {
                    Code = (o.Code ?? string.Empty).Trim(),
                    Name = (o.Name ?? string.Empty).Trim(),
                    IsActive = o.IsActive,
                    DueDiligenceServiceOutputOptions = o.Options.Select(oo => new DueDiligenceServiceOutputOption
                    {
                        TypeCode = (oo.TypeCode ?? string.Empty).Trim(),
                        Code = (oo.Code ?? string.Empty).Trim(),
                        Name = (oo.Name ?? string.Empty).Trim(),
                        DefaultValue = (oo.DefaultValue ?? string.Empty).Trim(),
                        IsActive = oo.IsActive
                    }).ToList()
                }).ToList()
            };

            _dbContext.DueDiligenceServices.Add(entity);
            await _dbContext.SaveChangesAsync();

            return await GetServiceByIdAsync(entity.Id);
        }

        public async Task<DueDiligenceService?> UpdateServiceAsync(int id, DueDiligenceServiceSubmission submission)
        {
            if (submission == null) return null;

            var entity = await _dbContext.DueDiligenceServices
                .Include(s => s.DueDiligenceServiceOptions)
                .Include(s => s.DueDiligenceServiceOutputs)
                    .ThenInclude(o => o.DueDiligenceServiceOutputOptions)
                .FirstOrDefaultAsync(s => s.Id == id && !s.IsDeleted);

            if (entity == null)
                return null;

            var code = (submission.Code ?? string.Empty).Trim();
            var name = (submission.Name ?? string.Empty).Trim();
            var description = (submission.Description ?? string.Empty).Trim();
            var baseUrl = (submission.BaseUrl ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(code))
                throw new ArgumentException("Code is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Name is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(description))
                throw new ArgumentException("Description is required.", nameof(submission));

            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new ArgumentException("BaseUrl is required.", nameof(submission));

            var exists = await _dbContext.DueDiligenceServices.AnyAsync(s => s.Id != id && s.Code == code && !s.IsDeleted);

            if (exists)
                return null;

            entity.Code = code;
            entity.Name = name;
            entity.Description = description;
            entity.BaseUrl = baseUrl;
            entity.IsActive = submission.IsActive;

            // Update Service Options
            var existingServiceOptions = entity.DueDiligenceServiceOptions.ToList();
            var serviceOptionSubmissionCodes = submission.Options.Select(o => (o.Code ?? string.Empty).Trim().ToUpperInvariant()).ToList();

            foreach (var optSubmission in submission.Options)
            {
                var optCode = (optSubmission.Code ?? string.Empty).Trim();
                var existingOpt = existingServiceOptions.FirstOrDefault(o => o.Code.Equals(optCode, StringComparison.OrdinalIgnoreCase));

                if (existingOpt != null)
                {
                    existingOpt.TypeCode = (optSubmission.TypeCode ?? string.Empty).Trim();
                    existingOpt.Name = (optSubmission.Name ?? string.Empty).Trim();
                    existingOpt.DefaultValue = (optSubmission.DefaultValue ?? string.Empty).Trim();
                    existingOpt.Metadata = optSubmission.Metadata;
                    existingOpt.IsActive = true;
                    existingOpt.IsDeleted = false;
                }
                else
                {
                    entity.DueDiligenceServiceOptions.Add(new DueDiligenceServiceOption
                    {
                        TypeCode = (optSubmission.TypeCode ?? string.Empty).Trim(),
                        Code = optCode,
                        Name = (optSubmission.Name ?? string.Empty).Trim(),
                        DefaultValue = (optSubmission.DefaultValue ?? string.Empty).Trim(),
                        Metadata = optSubmission.Metadata,
                        IsActive = true
                    });
                }
            }

            foreach (var existingOpt in existingServiceOptions.Where(o => !serviceOptionSubmissionCodes.Contains(o.Code.ToUpperInvariant())))
            {
                existingOpt.IsDeleted = true;
            }

            // Update Outputs
            var existingOutputs = entity.DueDiligenceServiceOutputs.ToList();

            // Collect all submission codes
            var submissionCodes = submission.Outputs.Select(o => (o.Code ?? string.Empty).Trim().ToUpperInvariant()).ToList();

            foreach (var outputSubmission in submission.Outputs)
            {
                var outputCode = (outputSubmission.Code ?? string.Empty).Trim();
                var existingOutput = existingOutputs.FirstOrDefault(o => o.Code.Equals(outputCode, StringComparison.OrdinalIgnoreCase));

                if (existingOutput != null)
                {
                    existingOutput.Name = (outputSubmission.Name ?? string.Empty).Trim();
                    existingOutput.IsActive = outputSubmission.IsActive;
                    existingOutput.IsDeleted = false;

                    // Update Output Options
                    var existingOptions = existingOutput.DueDiligenceServiceOutputOptions.ToList();

                    var optionSubmissionCodes = outputSubmission.Options.Select(o => (o.Code ?? string.Empty).Trim().ToUpperInvariant()).ToList();

                    foreach (var optionSubmission in outputSubmission.Options)
                    {
                        var optionCode = (optionSubmission.Code ?? string.Empty).Trim();
                        var existingOption = existingOptions.FirstOrDefault(o => o.Code.Equals(optionCode, StringComparison.OrdinalIgnoreCase));

                        if (existingOption != null)
                        {
                            existingOption.TypeCode = (optionSubmission.TypeCode ?? string.Empty).Trim();
                            existingOption.Name = (optionSubmission.Name ?? string.Empty).Trim();
                            existingOption.DefaultValue = (optionSubmission.DefaultValue ?? string.Empty).Trim();
                            existingOption.IsActive = optionSubmission.IsActive;
                            existingOption.IsDeleted = false;
                        }
                        else
                        {
                            existingOutput.DueDiligenceServiceOutputOptions.Add(new DueDiligenceServiceOutputOption
                            {
                                TypeCode = (optionSubmission.TypeCode ?? string.Empty).Trim(),
                                Code = optionCode,
                                Name = (optionSubmission.Name ?? string.Empty).Trim(),
                                DefaultValue = (optionSubmission.DefaultValue ?? string.Empty).Trim(),
                                IsActive = optionSubmission.IsActive
                            });
                        }
                    }

                    // Mark options not in submission as deleted
                    foreach (var opt in existingOptions.Where(o => !optionSubmissionCodes.Contains(o.Code.ToUpperInvariant())))
                    {
                        opt.IsDeleted = true;
                    }
                }
                else
                {
                    entity.DueDiligenceServiceOutputs.Add(new DueDiligenceServiceOutput
                    {
                        Code = outputCode,
                        Name = (outputSubmission.Name ?? string.Empty).Trim(),
                        IsActive = outputSubmission.IsActive,
                        DueDiligenceServiceOutputOptions = outputSubmission.Options.Select(oo => new DueDiligenceServiceOutputOption
                        {
                            TypeCode = (oo.TypeCode ?? string.Empty).Trim(),
                            Code = (oo.Code ?? string.Empty).Trim(),
                            Name = (oo.Name ?? string.Empty).Trim(),
                            DefaultValue = (oo.DefaultValue ?? string.Empty).Trim(),
                            IsActive = oo.IsActive
                        }).ToList()
                    });
                }
            }

            // Mark outputs not in submission as deleted
            foreach (var existingOutput in existingOutputs.Where(o => !submissionCodes.Contains(o.Code.ToUpperInvariant())))
            {
                existingOutput.IsDeleted = true;
            }

            await _dbContext.SaveChangesAsync();
            return await GetServiceByIdAsync(entity.Id);
        }
    }
}
