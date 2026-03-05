using UnifiedPlatform.Common.Results;
using UnifiedPlatform.WebApi.Modules.Support.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.Support.Services;

public interface IErrorCodeLookupService
{
    Task<Result<IEnumerable<ErrorCodeMappingDto>>> GetAllMappingsAsync(bool includeInactive = true);
    Task<Result<ErrorCodeMappingDto>> CreateMappingAsync(ErrorCodeMappingCreateRequest request);
    Task<Result<ErrorCodeMappingDto>> UpdateMappingAsync(int id, ErrorCodeMappingUpdateRequest request);
    Task<Result> DeleteMappingAsync(int id);
}
