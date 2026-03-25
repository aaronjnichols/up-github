using UnifiedPlatform.Models.DueDiligenceSchema;
using UnifiedPlatform.WebApi.Modules.DueDiligence.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.DueDiligence;

public static class DueDiligenceMappings
{
    public static DueDiligenceReportRequestViewModel ToViewModel(DueDiligenceReportRequest item)
        => new()
        {
            Id = item.Id,
            Files = item.DueDiligenceReportRequestFiles
                .Where(file => !file.IsDeleted)
                .OrderBy(file => file.Id)
                .Select(file => new DueDiligenceReportRequestFileViewModel
                {
                    Id = file.Id,
                    FileName = file.FileName,
                    FileType = file.FileType,
                    FileSize = file.FileSize,
                    FileUrl = file.FileUrl
                })
                .ToList(),
            ProjectName = item.ProjectName,
            ProjectNumber = item.ProjectNumber,
            CompanyName = item.CompanyName,
            DrawnBy = item.DrawnBy,
            LogoUrl = item.LogoUrl,
            MapScale = item.MapScale,
            IncludeReport = item.IncludeReport,
            Status = item.Status,
            CreatedUtc = item.CreatedUtc,
            CreatedBy = item.CreatedBy,
            ModifiedUtc = item.ModifiedUtc,
            ModifiedBy = item.ModifiedBy,
            ProcessingStartedUtc = item.ProcessingStartedUtc,
            ProcessingCompletedUtc = item.ProcessingCompletedUtc,
            Outputs = item.DueDiligenceReportRequestOutputs
                .Where(output => !output.IsDeleted)
                .OrderByDescending(output => output.CreatedUtc)
                .ThenByDescending(output => output.Id)
                .Select(ToViewModel)
                .ToList()
        };

    public static DueDiligenceReportRequestOutputViewModel ToViewModel(DueDiligenceReportRequestOutput item)
        => new()
        {
            Id = item.Id,
            ReportRequestId = item.ReportRequestId,
            FileName = item.FileName,
            FileType = item.FileType,
            FileSize = item.FileSize,
            FileUrl = item.FileUrl,
            CreatedUtc = item.CreatedUtc,
            CreatedBy = item.CreatedBy,
            ModifiedUtc = item.ModifiedUtc,
            ModifiedBy = item.ModifiedBy
        };
}
