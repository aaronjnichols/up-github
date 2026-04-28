using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence.Services;

public class DueDiligenceReportPromptProfilesService(
    UnifiedPlatformDataContext dbContext) : IDueDiligenceReportPromptProfilesService
{
    public static readonly string[] RequiredPromptTypes = ["SYSTEM", "REPORT_GUIDE"];

    public async Task<IReadOnlyList<DueDiligenceReportPromptProfileViewModel>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var profiles = await dbContext.DueDiligenceReportPromptProfiles
            .Include(x => x.DueDiligencePrompts.Where(prompt => !prompt.IsDeleted))
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Code)
            .ToListAsync(cancellationToken);

        return profiles.Select(MapToViewModel).ToList();
    }

    public async Task<IReadOnlyList<DueDiligenceReportPromptProfileSummaryViewModel>> GetActiveSummariesAsync(CancellationToken cancellationToken = default)
    {
        var profiles = await dbContext.DueDiligenceReportPromptProfiles
            .Include(x => x.DueDiligencePrompts.Where(prompt => !prompt.IsDeleted))
            .AsNoTracking()
            .Where(x => !x.IsDeleted && x.IsActive)
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Code)
            .ToListAsync(cancellationToken);

        return profiles
            .Where(HasRequiredPrompts)
            .Select(MapToSummaryViewModel)
            .ToList();
    }

    public async Task<Result<DueDiligenceReportPromptProfileViewModel>> CreateProfileAsync(
        DueDiligenceReportPromptProfileSubmission submission,
        CancellationToken cancellationToken = default)
    {
        var validation = ValidateProfileSubmission(submission);
        if (validation.IsFailure)
        {
            return Result.Failure<DueDiligenceReportPromptProfileViewModel>(validation.Error);
        }

        var code = NormalizeCode(submission.Code);
        var exists = await dbContext.DueDiligenceReportPromptProfiles
            .AnyAsync(x => x.Code == code && !x.IsDeleted, cancellationToken);
        if (exists)
        {
            return Result.Failure<DueDiligenceReportPromptProfileViewModel>(
                Error.Conflict("A due diligence report prompt profile with the same code already exists."));
        }

        var entity = new DueDiligenceReportPromptProfile
        {
            Code = code,
            Name = submission.Name.Trim(),
            Description = submission.Description.Trim(),
            IsActive = submission.IsActive,
            IsDeleted = false
        };

        dbContext.DueDiligenceReportPromptProfiles.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapToViewModel(entity);
    }

    public async Task<Result<DueDiligenceReportPromptProfileViewModel>> UpdateProfileAsync(
        int id,
        DueDiligenceReportPromptProfileSubmission submission,
        CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.DueDiligenceReportPromptProfiles
            .Include(x => x.DueDiligencePrompts.Where(prompt => !prompt.IsDeleted))
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (entity is null)
        {
            return Result.Failure<DueDiligenceReportPromptProfileViewModel>(Error.NotFound("Due diligence report prompt profile", id));
        }

        var validation = ValidateProfileSubmission(submission);
        if (validation.IsFailure)
        {
            return Result.Failure<DueDiligenceReportPromptProfileViewModel>(validation.Error);
        }

        var code = NormalizeCode(submission.Code);
        var exists = await dbContext.DueDiligenceReportPromptProfiles
            .AnyAsync(x => x.Id != id && x.Code == code && !x.IsDeleted, cancellationToken);
        if (exists)
        {
            return Result.Failure<DueDiligenceReportPromptProfileViewModel>(
                Error.Conflict("A due diligence report prompt profile with the same code already exists."));
        }

        entity.Code = code;
        entity.Name = submission.Name.Trim();
        entity.Description = submission.Description.Trim();
        entity.IsActive = submission.IsActive;

        await dbContext.SaveChangesAsync(cancellationToken);

        return MapToViewModel(entity);
    }

    public async Task<Result<IReadOnlyList<DueDiligencePromptViewModel>>> GetLatestPromptsAsync(
        int promptProfileId,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.DueDiligenceReportPromptProfiles
            .Include(x => x.DueDiligencePrompts.Where(prompt => !prompt.IsDeleted))
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == promptProfileId && !x.IsDeleted, cancellationToken);
        if (profile is null)
        {
            return Result.Failure<IReadOnlyList<DueDiligencePromptViewModel>>(
                Error.NotFound("Due diligence report prompt profile", promptProfileId));
        }

        return Result.Success(GetLatestPromptViewModels(profile));
    }

    public async Task<Result<DueDiligencePromptViewModel>> CreatePromptAsync(
        int promptProfileId,
        DueDiligencePromptCreateRequest request,
        CancellationToken cancellationToken = default)
    {
        var profile = await dbContext.DueDiligenceReportPromptProfiles
            .FirstOrDefaultAsync(x => x.Id == promptProfileId && !x.IsDeleted, cancellationToken);
        if (profile is null)
        {
            return Result.Failure<DueDiligencePromptViewModel>(Error.NotFound("Due diligence report prompt profile", promptProfileId));
        }

        var promptType = request.PromptType.Trim().ToUpperInvariant();
        var prompt = request.Prompt.Trim();

        if (string.IsNullOrWhiteSpace(promptType))
        {
            return Result.Failure<DueDiligencePromptViewModel>(Error.Validation("Prompt type is required."));
        }

        if (promptType.Length > 50)
        {
            return Result.Failure<DueDiligencePromptViewModel>(Error.Validation("Prompt type must be 50 characters or fewer."));
        }

        if (string.IsNullOrWhiteSpace(prompt))
        {
            return Result.Failure<DueDiligencePromptViewModel>(Error.Validation("Prompt text is required."));
        }

        var entity = new DueDiligencePrompt
        {
            PromptProfileId = promptProfileId,
            PromptType = promptType,
            Prompt = prompt,
            IsDeleted = false
        };

        dbContext.DueDiligencePrompts.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        entity.PromptProfile = profile;

        return MapToPromptViewModel(entity, profile.Code);
    }

    private static Result ValidateProfileSubmission(DueDiligenceReportPromptProfileSubmission submission)
    {
        if (submission is null)
        {
            return Result.Failure(Error.Validation("Report prompt profile is required."));
        }

        var code = NormalizeCode(submission.Code);
        if (string.IsNullOrWhiteSpace(code))
        {
            return Result.Failure(Error.Validation("Code is required."));
        }

        if (code.Length > 50)
        {
            return Result.Failure(Error.Validation("Code must be 50 characters or fewer."));
        }

        if (string.IsNullOrWhiteSpace(submission.Name))
        {
            return Result.Failure(Error.Validation("Name is required."));
        }

        if (submission.Name.Trim().Length > 255)
        {
            return Result.Failure(Error.Validation("Name must be 255 characters or fewer."));
        }

        if (submission.Description.Trim().Length > 4000)
        {
            return Result.Failure(Error.Validation("Description must be 4000 characters or fewer."));
        }

        return Result.Success();
    }

    private static DueDiligenceReportPromptProfileViewModel MapToViewModel(DueDiligenceReportPromptProfile entity)
        => new()
        {
            Id = entity.Id,
            Code = entity.Code,
            Name = entity.Name,
            Description = entity.Description,
            IsActive = entity.IsActive,
            HasRequiredPrompts = HasRequiredPrompts(entity),
            CreatedUtc = entity.CreatedUtc,
            CreatedBy = entity.CreatedBy,
            ModifiedUtc = entity.ModifiedUtc,
            ModifiedBy = entity.ModifiedBy,
            Prompts = GetLatestPromptViewModels(entity).ToList()
        };

    private static DueDiligenceReportPromptProfileSummaryViewModel MapToSummaryViewModel(DueDiligenceReportPromptProfile entity)
        => new()
        {
            Id = entity.Id,
            Code = entity.Code,
            Name = entity.Name,
            Description = entity.Description,
            IsActive = entity.IsActive,
            HasRequiredPrompts = HasRequiredPrompts(entity)
        };

    private static IReadOnlyList<DueDiligencePromptViewModel> GetLatestPromptViewModels(DueDiligenceReportPromptProfile profile)
    {
        var latestByType = profile.DueDiligencePrompts
            .Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.ModifiedUtc)
            .ThenByDescending(x => x.Id)
            .GroupBy(x => x.PromptType.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

        var promptTypes = latestByType.Keys
            .Concat(RequiredPromptTypes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

        return promptTypes
            .Select(promptType => latestByType.TryGetValue(promptType, out var prompt)
                ? MapToPromptViewModel(prompt, profile.Code)
                : new DueDiligencePromptViewModel
                {
                    PromptProfileId = profile.Id,
                    PromptProfileCode = profile.Code,
                    PromptType = promptType
                })
            .ToList();
    }

    private static DueDiligencePromptViewModel MapToPromptViewModel(DueDiligencePrompt entity, string profileCode)
        => new()
        {
            Id = entity.Id,
            PromptProfileId = entity.PromptProfileId,
            PromptProfileCode = profileCode,
            PromptType = entity.PromptType,
            Prompt = entity.Prompt,
            CreatedUtc = entity.CreatedUtc,
            CreatedBy = entity.CreatedBy,
            ModifiedUtc = entity.ModifiedUtc,
            ModifiedBy = entity.ModifiedBy
        };

    private static bool HasRequiredPrompts(DueDiligenceReportPromptProfile profile)
    {
        var promptTypes = profile.DueDiligencePrompts
            .Where(x => !x.IsDeleted && !string.IsNullOrWhiteSpace(x.Prompt))
            .Select(x => x.PromptType.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return RequiredPromptTypes.All(promptTypes.Contains);
    }

    private static string NormalizeCode(string code)
        => code.Trim().ToUpperInvariant().Replace(' ', '_');
}
