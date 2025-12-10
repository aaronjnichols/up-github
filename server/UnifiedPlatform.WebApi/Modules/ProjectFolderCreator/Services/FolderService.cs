using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public class FolderService : IFolderService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public FolderService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<ProjectFolderCreatorFolder?> GetByIdAsync(int id)
        {
            return await _dbContext.ProjectFolderCreatorFolders
                .FirstOrDefaultAsync(f => f.Id == id);
        }

        public async Task<ProjectFolderCreatorFolder> CreateAsync(ProjectFolderCreatorFolder folder)
        {
            _dbContext.ProjectFolderCreatorFolders.Add(folder);
            await _dbContext.SaveChangesAsync();
            return folder;
        }

        public async Task<ProjectFolderCreatorFolder?> UpdateAsync(int id, ProjectFolderCreatorFolder folder)
        {
            var existing = await _dbContext.ProjectFolderCreatorFolders.FindAsync(id);
            if (existing == null)
                return null;

            existing.Name = folder.Name;
            existing.ParentFolderId = folder.ParentFolderId;

            await _dbContext.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var folder = await _dbContext.ProjectFolderCreatorFolders.FindAsync(id);
            if (folder == null)
                return false;

            folder.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
