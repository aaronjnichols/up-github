using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public class StandardService : IStandardService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public StandardService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IEnumerable<ProjectFolderCreatorStandard>> GetAllAsync()
        {
            return await _dbContext.ProjectFolderCreatorStandards
                .AsNoTracking()
                .Include(s => s.ProjectFolderCreatorFiles.Where(file => file.IsDeleted == false))
                .Include(s => s.ProjectFolderCreatorFolders.Where(folder => folder.IsDeleted == false))
                .Include(s => s.Servers.Where(server => server.IsDeleted == false))
                    .ThenInclude(server => server.Office)
                .Where(x => !x.IsDeleted)
                .OrderBy(x => x.Name)
                .AsSplitQuery()
                .ToListAsync();
        }

        public async Task<ProjectFolderCreatorStandard?> GetByIdAsync(int id)
        {
            return await _dbContext.ProjectFolderCreatorStandards
                .AsNoTracking()
                .Include(s => s.ProjectFolderCreatorFiles.Where(file => file.IsDeleted == false))
                .Include(s => s.ProjectFolderCreatorFolders.Where(folder => folder.IsDeleted == false))
                .Include(s => s.Servers.Where(server => server.IsDeleted == false))
                    .ThenInclude(server => server.Office)
                .AsSplitQuery()
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<ProjectFolderCreatorStandard> CreateAsync(ProjectFolderCreatorStandard standard)
        {
            _dbContext.ProjectFolderCreatorStandards.Add(standard);
            await _dbContext.SaveChangesAsync();
            return standard;
        }

        public async Task<ProjectFolderCreatorStandard?> UpdateAsync(int id, ProjectFolderCreatorStandard standard)
        {
            var existing = await _dbContext.ProjectFolderCreatorStandards.FindAsync(id);
            if (existing == null)
                return null;

            existing.Name = standard.Name;

            await _dbContext.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var standard = await _dbContext.ProjectFolderCreatorStandards.FindAsync(id);

            if (standard == null)
                return false;

            standard.IsDeleted = true;

            await _dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> ResetAsync(int id)
        {
            await _dbContext.ProjectFolderCreatorFiles
                .Where(file => file.StandardId == id)
                .ExecuteUpdateAsync(f => f.SetProperty(file => file.IsDeleted, true));

            await _dbContext.ProjectFolderCreatorFolders
                .Where(folder => folder.StandardId == id)
                .ExecuteUpdateAsync(f => f.SetProperty(folder => folder.IsDeleted, true));

            await _dbContext.SaveChangesAsync();

            return true;
        }
    }
}
