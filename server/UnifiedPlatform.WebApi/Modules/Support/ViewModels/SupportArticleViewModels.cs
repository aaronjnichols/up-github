namespace UnifiedPlatform.WebApi.Modules.Support.ViewModels;

public record SupportArticleListDto(
    int Id,
    string Title,
    string Slug,
    string Summary,
    byte Status,
    long CreatedAt,
    long? ModifiedAt
);

public record SupportArticleDetailDto(
    int Id,
    string Title,
    string Slug,
    string Summary,
    string ContentJson,
    byte Status,
    long CreatedAt,
    string CreatedBy,
    long? ModifiedAt,
    string? ModifiedBy
);

public record SupportArticleCreateRequest(
    string Title,
    string Summary,
    string ContentJson
);

public record SupportArticleUpdateRequest(
    string Title,
    string Summary,
    string ContentJson,
    byte Status
);
