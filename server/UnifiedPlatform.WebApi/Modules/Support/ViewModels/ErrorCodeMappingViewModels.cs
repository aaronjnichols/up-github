namespace UnifiedPlatform.WebApi.Modules.Support.ViewModels;

public record ErrorCodeMappingDto(
    int Id,
    string ErrorCode,
    int ArticleId,
    string ArticleTitle,
    string? ArticleSlug,
    string Description,
    bool IsActive
);

public record ErrorCodeMappingCreateRequest(
    string ErrorCode,
    int ArticleId,
    string Description
);

public record ErrorCodeMappingUpdateRequest(
    string ErrorCode,
    int ArticleId,
    string Description
);
