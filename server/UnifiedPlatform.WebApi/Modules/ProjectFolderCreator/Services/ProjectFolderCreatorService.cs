using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public class ProjectFolderCreatorService : IProjectFolderCreatorService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public ProjectFolderCreatorService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        /// <inheritdoc />
        public async Task<List<ProjectFolderQueueEntryViewModel>> GetRecentlyQueuedProjectFolders(int skip = 0, int take = 1000)
        {
            var entries = await _dbContext.ProjectFolderCreatorProjectFolderQueueEntries
                .Where(x => x.IsDeleted == false)
                .OrderByDescending(x => x.Id)
                .Skip(skip)
                .Take(take)
                .ToListAsync();

            var officeMappings = await _dbContext.ProjectFolderCreatorServers
                .Select(s => new
                {
                    OfficeId = s.OfficeId,
                    Name = s.Name.ToLower(),
                    Alias = s.Alias != null ? s.Alias.ToLower() : null,
                    OfficeName = s.Office.Name
                })
                .ToListAsync();

            var result = entries.Select(queueEntry =>
            {
                var officeName = queueEntry.OfficeName;

                if (string.IsNullOrWhiteSpace(officeName) && queueEntry.OfficeId.HasValue)
                {
                    officeName = officeMappings
                        .FirstOrDefault(m => m.OfficeId == queueEntry.OfficeId.Value)
                        ?.OfficeName;
                }

                if (string.IsNullOrWhiteSpace(officeName))
                {
                    var serverShortName = queueEntry.ServerName.TrimStart('\\').Split('.')[0].ToLower();
                    officeName = officeMappings.FirstOrDefault(m =>
                        m.Name.TrimStart('\\').Split('.')[0] == serverShortName ||
                        (m.Alias != null && m.Alias.TrimStart('\\').Split('.')[0] == serverShortName))
                        ?.OfficeName;
                }

                return new ProjectFolderQueueEntryViewModel
                {
                    Id = queueEntry.Id,
                    StandardId = queueEntry.StandardId,
                    OfficeName = officeName ?? "Unknown Office",
                    ServerName = queueEntry.ServerName,
                    BaseDirectory = queueEntry.BaseDirectory,
                    ProjectNumber = queueEntry.ProjectNumber,
                    ProjectName = queueEntry.ProjectName,
                    ParentFolderName = queueEntry.ParentFolderName,
                    ScriptPath = queueEntry.ScriptPath,
                    IsCompleted = queueEntry.IsCompleted,
                    IsErrored = queueEntry.IsErrored,
                    CreatedUtc = queueEntry.CreatedUtc,
                    CreatedBy = queueEntry.CreatedBy,
                    ModifiedUtc = queueEntry.ModifiedUtc,
                    ModifiedBy = queueEntry.ModifiedBy
                };
            }).ToList();

            return result;
        }

        public async Task<string> GetProjectFolderQueueEntryLog(int id)
        {
            var logEntry = await _dbContext.ProjectFolderCreatorProjectFolderQueueEntries.FindAsync(id);

            if (logEntry == null)
                return string.Empty;

            return logEntry.Log ?? string.Empty;
        }

        /// <inheritdoc />
        public async Task<bool> QueueCreateProjectFolder(CreateProjectFolderRequest createProjectFolderRequest)
        {
            var server = await _dbContext.ProjectFolderCreatorServers
                .Include(s => s.Office)
                .FirstOrDefaultAsync(s => s.Id == createProjectFolderRequest.ServerId && !s.IsDeleted);

            if (server == null)
                return false;

            var queueEntry = new ProjectFolderCreatorProjectFolderQueueEntry
            {
                StandardId = createProjectFolderRequest.StandardId,
                OfficeId = server.OfficeId,
                OfficeName = server.Office.Name,
                ServerName = server.Name,
                BaseDirectory = server.BaseDirectory,
                ProjectNumber = createProjectFolderRequest.ProjectNumber,
                ProjectName = createProjectFolderRequest.ProjectName ?? string.Empty,
                ParentFolderName = createProjectFolderRequest.ParentFolderName,
                ScriptPath = server.ScriptPath,
                IsCompleted = false,
                IsErrored = false
            };
            _dbContext.ProjectFolderCreatorProjectFolderQueueEntries.Add(queueEntry);
            var result = await _dbContext.SaveChangesAsync();

            if (result > 0)
                return true;

            return false;
        }
    }
}
