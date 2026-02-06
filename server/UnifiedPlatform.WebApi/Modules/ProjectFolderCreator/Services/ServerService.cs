using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;

namespace UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services
{
    public class ServerService : IServerService
    {
        private readonly UnifiedPlatformDataContext _dbContext;

        public ServerService(UnifiedPlatformDataContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<IEnumerable<ProjectFolderCreatorServer>> GetAllAsync()
        {
            return await _dbContext.ProjectFolderCreatorServers
                .Include(s => s.Office)
                .Include(s => s.Standards.Where(st => !st.IsDeleted))
                .Where(s => !s.IsDeleted)
                .OrderBy(x => x.Name)
                .ToListAsync();
        }

        public async Task<ProjectFolderCreatorServer?> GetByIdAsync(int id)
        {
            return await _dbContext.ProjectFolderCreatorServers
                .Include(s => s.Office)
                .Include(s => s.Standards.Where(st => !st.IsDeleted))
                .OrderBy(x => x.Name)
                .FirstOrDefaultAsync(s => s.Id == id);
        }

        public async Task<IEnumerable<ProjectFolderCreatorServer>> GetByOfficeIdAsync(int officeId)
        {
            return await _dbContext.ProjectFolderCreatorServers
                .Include(s => s.Office)
                .Include(s => s.Standards.Where(st => !st.IsDeleted))
                .Where(s => s.OfficeId == officeId)
                .OrderBy(x => x.Name)
                .ToListAsync();
        }

        public async Task<ProjectFolderCreatorServer> CreateAsync(ProjectFolderCreatorServer server)
        {
            _dbContext.ProjectFolderCreatorServers.Add(server);
            await _dbContext.SaveChangesAsync();
            return server;
        }

        public async Task<ProjectFolderCreatorServer?> UpdateAsync(int id, ProjectFolderCreatorServer server)
        {
            var existing = await _dbContext.ProjectFolderCreatorServers.Include(x => x.Office).Where(x => x.Id == id).FirstOrDefaultAsync();

            if (existing == null)
                return null;

            existing.Name = server.Name;
            existing.Alias = server.Alias;
            existing.BaseDirectory = server.BaseDirectory;
            existing.OfficeId = server.OfficeId;
            existing.IsParentFolderRequired = server.IsParentFolderRequired;
            existing.ScriptPath = server.ScriptPath;

            await _dbContext.SaveChangesAsync();
            return existing;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var server = await _dbContext.ProjectFolderCreatorServers.FindAsync(id);
            if (server == null)
                return false;

            _dbContext.ProjectFolderCreatorServers.Remove(server);
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> AddStandardToServerAsync(int serverId, int standardId)
        {
            var server = await _dbContext.ProjectFolderCreatorServers
                .Include(s => s.Standards.Where(standard => standard.IsDeleted == false))
                .FirstOrDefaultAsync(s => s.Id == serverId);

            if (server == null)
                return false;

            var standard = await _dbContext.ProjectFolderCreatorStandards.FindAsync(standardId);
            if (standard == null)
                return false;

            if (server.Standards.Any(s => s.Id == standardId))
                return false;

            server.Standards.Add(standard);
            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<bool> RemoveStandardFromServerAsync(int serverId, int standardId)
        {
            var server = await _dbContext
                .ProjectFolderCreatorServers
                .Include(x => x.Standards.Where(standard => standard.IsDeleted == false))
                .FirstOrDefaultAsync(s => s.Id == serverId);

            if (server == null)
                return false;

            var standard = server.Standards.FirstOrDefault(s => s.Id == standardId);

            if (standard == null)
                return false;

            server.Standards.Remove(standard);

            await _dbContext.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<string>> GetDirectoriesAsync(int serverId)
        {
            var server = await _dbContext.ProjectFolderCreatorServers.FindAsync(serverId);

            if (server == null)
                return Enumerable.Empty<string>();

            string path = $"\\\\{server.Name}\\{server.BaseDirectory}";

            if (!Directory.Exists(path))
                return Enumerable.Empty<string>();

            return Directory.GetDirectories(path)
                .Select(Path.GetFileName)
                .Where(name => !string.IsNullOrEmpty(name))
                .Cast<string>()
                .OrderBy(name => name);
        }

        public async Task<bool> CreateDirectoryAsync(int serverId, string directoryName)
        {
            var server = await _dbContext.ProjectFolderCreatorServers.FindAsync(serverId);

            if (server == null)
                return false;

            string basePath = $"\\\\{server.Name}\\{server.BaseDirectory}";

            if (!Directory.Exists(basePath))
                return false;

            string fullPath = Path.Combine(basePath, directoryName);

            if (Directory.Exists(fullPath))
                return false;

            try
            {
                Directory.CreateDirectory(fullPath);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ValidateScriptPathAsync(string scriptPath)
        {
            if (string.IsNullOrWhiteSpace(scriptPath))
                return false;

            return await Task.Run(() => File.Exists(scriptPath));
        }
    }
}
