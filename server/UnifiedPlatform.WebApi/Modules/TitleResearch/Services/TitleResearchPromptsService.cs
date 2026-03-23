using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Common.Results;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.Models.TitleResearchSchema;
using UnifiedPlatform.WebApi.Modules.TitleResearch.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.TitleResearch.Services;

public class TitleResearchPromptsService(
    UnifiedPlatformDataContext dbContext,
    ICurrentUserService currentUserService) : ITitleResearchPromptsService
{
    private static readonly string[] DefaultPromptTypes = ["SYSTEM", "USER"];

    public async Task<IReadOnlyList<TitleResearchPromptViewModel>> GetLatestByTypeAsync(CancellationToken cancellationToken = default)
    {
        var prompts = await dbContext.TitleResearchPrompts
            .Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.ModifiedUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);

        var latestByType = prompts
            .GroupBy(x => x.PromptType.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(x => x.Key, x => x.First(), StringComparer.OrdinalIgnoreCase);

        var promptTypes = latestByType.Keys
            .Concat(DefaultPromptTypes)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return promptTypes
            .Select(promptType => latestByType.TryGetValue(promptType, out var prompt)
                ? MapToViewModel(prompt)
                : new TitleResearchPromptViewModel { PromptType = promptType })
            .ToList();
    }

    public async Task<Result<TitleResearchPromptViewModel>> CreateAsync(TitleResearchPromptCreateRequest request, CancellationToken cancellationToken = default)
    {
        var promptType = request.PromptType.Trim().ToUpperInvariant();
        var prompt = request.Prompt.Trim();

        if (string.IsNullOrWhiteSpace(promptType))
        {
            return Result.Failure<TitleResearchPromptViewModel>(new Error("Validation", "Prompt type is required."));
        }

        if (string.IsNullOrWhiteSpace(prompt))
        {
            return Result.Failure<TitleResearchPromptViewModel>(new Error("Validation", "Prompt text is required."));
        }

        if (promptType.Length > 50)
        {
            return Result.Failure<TitleResearchPromptViewModel>(new Error("Validation", "Prompt type must be 50 characters or fewer."));
        }

        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var currentUser = currentUserService.GetCurrentUser();
        var entity = new TitleResearchPrompt
        {
            PromptType = promptType,
            Prompt = prompt,
            CreatedUtc = now,
            CreatedBy = currentUser,
            ModifiedUtc = now,
            ModifiedBy = currentUser,
            IsDeleted = false
        };

        dbContext.TitleResearchPrompts.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapToViewModel(entity);
    }

    private static TitleResearchPromptViewModel MapToViewModel(TitleResearchPrompt entity)
        => new()
        {
            Id = entity.Id,
            PromptType = entity.PromptType,
            Prompt = entity.Prompt,
            CreatedUtc = entity.CreatedUtc,
            CreatedBy = entity.CreatedBy,
            ModifiedUtc = entity.ModifiedUtc,
            ModifiedBy = entity.ModifiedBy
        };
}
