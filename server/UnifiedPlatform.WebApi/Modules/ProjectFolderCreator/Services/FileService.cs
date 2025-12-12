using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public class FileService : IFileService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public FileService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<ProjectFolderCreatorFile?> GetByIdAsync(int id)
        {
            return await _dbContext.ProjectFolderCreatorFiles
                .FirstOrDefaultAsync(f => f.Id == id);
        }

        public async Task<IEnumerable<ProjectFolderCreatorFile>> GetByFolderIdAsync(int folderId)
        {
            return await _dbContext.ProjectFolderCreatorFiles
                .Include(f => f.Folder)
                .Where(f => f.FolderId == folderId && !f.IsDeleted)
                .OrderBy(f => f.Name)
                .ToListAsync();
        }

        public async Task<ProjectFolderCreatorFile> CreateAsync(ProjectFolderCreatorFile file)
        {
            _dbContext.ProjectFolderCreatorFiles.Add(file);
            await _dbContext.SaveChangesAsync();
            return file;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var file = await _dbContext.ProjectFolderCreatorFiles.FindAsync(id);

            if (file == null)
                return false;

            file.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
