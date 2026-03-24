using Microsoft.EntityFrameworkCore;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.ProjectFolderCreatorSchema;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.Services;
using UnifiedPlatform.WebApi.Modules.ProjectFolderCreator.ViewModels;

namespace UnifiedPlatform.Test.WebApi.ProjectFolderCreator.Services
{
    [TestClass]
    public class ProjectFolderCreatorServiceTests
    {
        private static UnifiedPlatformDataContext CreateDbContext(string databaseName)
        {
            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase(databaseName)
                .Options;

            return new UnifiedPlatformDataContext(options);
        }

        [TestMethod]
        public async Task QueueCreateProjectFolder_PersistsSelectedOfficeSnapshot()
        {
            await using var dbContext = CreateDbContext(nameof(QueueCreateProjectFolder_PersistsSelectedOfficeSnapshot));
            dbContext.ProjectFolderCreatorOffices.Add(new ProjectFolderCreatorOffice
            {
                Id = 10,
                Name = "Detroit",
                IsEnabled = true,
                CreatedBy = "AHI\\testuser",
                CreatedUtc = 1,
                ModifiedBy = "AHI\\testuser",
                ModifiedUtc = 1,
                IsDeleted = false
            });
            dbContext.ProjectFolderCreatorServers.Add(new ProjectFolderCreatorServer
            {
                Id = 20,
                Name = "srv-detroit",
                BaseDirectory = "Projects",
                OfficeId = 10,
                Office = dbContext.ProjectFolderCreatorOffices.Local.Single(x => x.Id == 10),
                IsParentFolderRequired = false,
                ScriptPath = "C:\\Scripts\\Create.ps1",
                CreatedBy = "AHI\\testuser",
                CreatedUtc = 1,
                ModifiedBy = "AHI\\testuser",
                ModifiedUtc = 1,
                IsDeleted = false
            });
            await dbContext.SaveChangesAsync();

            var service = new ProjectFolderCreatorService(dbContext);
            var request = new CreateProjectFolderRequest
            {
                ServerId = 20,
                StandardId = 30,
                ProjectNumber = "12345678",
                ProjectName = "Tower"
            };

            var result = await service.QueueCreateProjectFolder(request);

            Assert.IsTrue(result);
            var queueEntry = await dbContext.ProjectFolderCreatorProjectFolderQueueEntries.SingleAsync();
            Assert.AreEqual(10, queueEntry.OfficeId);
            Assert.AreEqual("Detroit", queueEntry.OfficeName);
            Assert.AreEqual("srv-detroit", queueEntry.ServerName);
        }

        [TestMethod]
        public async Task GetRecentlyQueuedProjectFolders_PrefersPersistedOfficeSnapshotOverCurrentServerMapping()
        {
            await using var dbContext = CreateDbContext(nameof(GetRecentlyQueuedProjectFolders_PrefersPersistedOfficeSnapshotOverCurrentServerMapping));
            dbContext.ProjectFolderCreatorOffices.AddRange(
                new ProjectFolderCreatorOffice
                {
                    Id = 10,
                    Name = "Detroit",
                    IsEnabled = true,
                    CreatedBy = "AHI\\testuser",
                    CreatedUtc = 1,
                    ModifiedBy = "AHI\\testuser",
                    ModifiedUtc = 1,
                    IsDeleted = false
                },
                new ProjectFolderCreatorOffice
                {
                    Id = 11,
                    Name = "Chicago",
                    IsEnabled = true,
                    CreatedBy = "AHI\\testuser",
                    CreatedUtc = 1,
                    ModifiedBy = "AHI\\testuser",
                    ModifiedUtc = 1,
                    IsDeleted = false
                });
            dbContext.ProjectFolderCreatorServers.Add(new ProjectFolderCreatorServer
            {
                Id = 20,
                Name = "srv-shared.domain.local",
                Alias = "srv-shared",
                BaseDirectory = "Projects",
                OfficeId = 11,
                Office = dbContext.ProjectFolderCreatorOffices.Local.Single(x => x.Id == 11),
                IsParentFolderRequired = false,
                CreatedBy = "AHI\\testuser",
                CreatedUtc = 1,
                ModifiedBy = "AHI\\testuser",
                ModifiedUtc = 1,
                IsDeleted = false
            });
            dbContext.ProjectFolderCreatorProjectFolderQueueEntries.Add(new ProjectFolderCreatorProjectFolderQueueEntry
            {
                Id = 30,
                StandardId = 40,
                OfficeId = 10,
                OfficeName = "Detroit",
                ServerName = "srv-shared.domain.local",
                BaseDirectory = "Projects",
                ProjectNumber = "12345678",
                ProjectName = "Tower",
                IsCompleted = false,
                IsErrored = false,
                CreatedBy = "AHI\\testuser",
                CreatedUtc = 1,
                ModifiedBy = "AHI\\testuser",
                ModifiedUtc = 1,
                IsDeleted = false
            });
            await dbContext.SaveChangesAsync();

            var service = new ProjectFolderCreatorService(dbContext);

            var entries = await service.GetRecentlyQueuedProjectFolders();

            Assert.AreEqual(1, entries.Count);
            Assert.AreEqual("Detroit", entries[0].OfficeName);
        }
    }
}
