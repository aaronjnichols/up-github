using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public class OfficeService : IOfficeService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public OfficeService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IEnumerable<ProjectFolderCreatorOffice>> GetAllAsync()
        {
            return await _dbContext.ProjectFolderCreatorOffices
                .Include(o => o.ProjectFolderCreatorServers.Where(x => x.IsDeleted == false))
                .Where(o => !o.IsDeleted)
                .OrderBy(x => x.Name)
                .ToListAsync();
        }

        public async Task<ProjectFolderCreatorOffice?> GetByIdAsync(int id)
        {
            return await _dbContext.ProjectFolderCreatorOffices
                .Include(o => o.ProjectFolderCreatorServers.Where(x => x.IsDeleted == false))
                .FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task<ProjectFolderCreatorOffice> CreateAsync(ProjectFolderCreatorOffice office)
        {
            _dbContext.ProjectFolderCreatorOffices.Add(office);
            await _dbContext.SaveChangesAsync();
            return office;
        }

        public async Task<ProjectFolderCreatorOffice?> UpdateAsync(int id, ProjectFolderCreatorOffice office)
        {
            var existing = await _dbContext.ProjectFolderCreatorOffices.FindAsync(id);
            if (existing == null)
                return null;

            existing.Name = office.Name;

            await _dbContext.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var office = await _dbContext.ProjectFolderCreatorOffices.FindAsync(id);
            if (office == null)
                return false;

            office.IsDeleted = true;
            await _dbContext.SaveChangesAsync();
            return true;
        }
    }
}
