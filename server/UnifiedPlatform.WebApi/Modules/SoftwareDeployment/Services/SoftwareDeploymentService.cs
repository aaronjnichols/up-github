using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.SoftwareDeploymentSchema;
using UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.Services;

public class SoftwareDeploymentService : ISoftwareDeploymentService
{
    private readonly UnifiedPlatformDataContext _unifiedPlatformDataContext;
    private readonly IPDQConnectService _pdqConnectService;

    public SoftwareDeploymentService(
        UnifiedPlatformDataContext unifiedPlatformDataContext,
        IPDQConnectService pdqConnectService
    )
    {
        _unifiedPlatformDataContext = unifiedPlatformDataContext;
        _pdqConnectService = pdqConnectService;
    }

    public async Task<Deployment> DeployPackageAsync(DeployRequest request)
    {
        var package = await _pdqConnectService.GetPackage(request.PackageId);

        if (package == null)
        {
            throw new ArgumentException("Invalid Package ID");
        }

        var computer = await _pdqConnectService.GetDevice(request.TargetId);

        if (computer == null)
        {
            throw new ArgumentException("Invalid Target ID");
        }

        await _pdqConnectService.DeployPackageAsync(packageId: request.PackageId, deviceIds: new List<String> { request.TargetId });

        var deployment = new SoftwareDeploymentDeployment
        {
            PackageId = request.PackageId,
            PackageName = package?.Name ?? "Unknown Package",
            PackageVersion = package?.LatestVersion ?? "",
            ComputerId = computer.Id,
            ComputerName = computer?.Name ?? "Unknown Computer",
            DeploymentStatus = ""
        };

        _unifiedPlatformDataContext.SoftwareDeploymentDeployments.Add(deployment);
        await _unifiedPlatformDataContext.SaveChangesAsync();

        return new Deployment
        {
            Id = deployment.Id,
            PackageId = deployment.PackageId,
            PackageName = deployment.PackageName,
            PackageVersion = deployment.PackageVersion,
            ComputerId = deployment.ComputerId,
            ComputerName = deployment.ComputerName,
            DeploymentStatus = deployment.DeploymentStatus,
            ScheduledDate = deployment.ScheduledDate,
            DeploymentDateUtc = deployment.DeploymentDateUtc,
            CompletedDateUtc = deployment.CompletedDateUtc,
            ErrorMessage = deployment.ErrorMessage,
            PDQDeploymentId = deployment.PDQDeploymentId,
            CreatedUtc = deployment.CreatedUtc,
            CreatedBy = deployment.CreatedBy,
            ModifiedUtc = deployment.ModifiedUtc,
            ModifiedBy = deployment.ModifiedBy,
            IsDeleted = deployment.IsDeleted
        };
    }

    public async Task<List<Deployment>> GetDeploymentHistoryAsync(DateTimeOffset since)
    {
        return await _unifiedPlatformDataContext.SoftwareDeploymentDeployments
            .Where(x =>
                x.CreatedUtc >= since.ToUnixTimeMilliseconds() &&
                x.IsDeleted == false
            )
            .Select(x => new Deployment
            {
                Id = x.Id,
                PackageId = x.PackageId,
                PackageName = x.PackageName,
                PackageVersion = x.PackageVersion,
                ComputerId = x.ComputerId,
                ComputerName = x.ComputerName,
                DeploymentStatus = x.DeploymentStatus,
                ScheduledDate = x.ScheduledDate,
                DeploymentDateUtc = x.DeploymentDateUtc,
                CompletedDateUtc = x.CompletedDateUtc,
                ErrorMessage = x.ErrorMessage,
                PDQDeploymentId = x.PDQDeploymentId,
                CreatedUtc = x.CreatedUtc,
                CreatedBy = x.CreatedBy,
                ModifiedUtc = x.ModifiedUtc,
                ModifiedBy = x.ModifiedBy,
                IsDeleted = x.IsDeleted
            })
            .OrderByDescending(x => x.CreatedUtc)
            .ToListAsync();
    }
}
