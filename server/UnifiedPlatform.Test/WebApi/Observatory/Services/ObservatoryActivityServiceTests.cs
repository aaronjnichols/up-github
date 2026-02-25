using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Modules;
using UnifiedPlatform.WebApi.Modules.Observatory.Services;
using UnifiedPlatform.WebApi.Modules.Observatory.ViewModels;

namespace UnifiedPlatform.Test.WebApi.Observatory.Services
{
    [TestClass]
    public class ObservatoryActivityServiceTests
    {
        [TestMethod]
        public async Task TrackRequestAsync_WhenNoActiveSession_InsertsNewSession()
        {
            var repositoryMock = CreateRepositoryMock();
            repositoryMock
                .Setup(x => x.TryUpdateActiveSessionAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<long>()))
                .ReturnsAsync(0);
            var service = CreateService(repositoryMock.Object, TimeSpan.FromMinutes(1));

            await service.TrackRequestAsync("AHI\\test.user", "/pto/requests", HttpMethods.Post);

            repositoryMock.Verify(x => x.FinalizeTimedOutSessionsAsync(It.IsAny<long>(), It.IsAny<long>()), Times.Once);
            repositoryMock.Verify(x => x.EndSessionsForOtherModulesAsync("AHI\\test.user", "PTO"), Times.Once);
            repositoryMock.Verify(x => x.TryUpdateActiveSessionAsync(
                "AHI\\test.user",
                "PTO",
                "/pto/requests",
                1,
                It.IsAny<long>()), Times.Once);
            repositoryMock.Verify(x => x.InsertSessionAsync(
                It.Is<ObservatoryActivityLogViewModel>(v =>
                    v.Username == "AHI\\test.user"
                    && v.ModuleCode == "PTO"
                    && v.Route == "/pto/requests"
                    && v.Ended == null
                    && v.EndReason == null
                    && v.InteractionCount == 1)), Times.Once);
        }

        [TestMethod]
        public async Task TrackRequestAsync_WhenRequestIsGet_TracksWithoutInteractionIncrement()
        {
            var repositoryMock = CreateRepositoryMock();
            repositoryMock
                .Setup(x => x.TryUpdateActiveSessionAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int>(),
                    It.IsAny<long>()))
                .ReturnsAsync(1);
            var service = CreateService(repositoryMock.Object, TimeSpan.FromMinutes(1));

            await service.TrackRequestAsync("AHI\\test.user", "/pto/requests", HttpMethods.Get);

            repositoryMock.Verify(x => x.TryUpdateActiveSessionAsync(
                "AHI\\test.user",
                "PTO",
                "/pto/requests",
                0,
                It.IsAny<long>()), Times.Once);
            repositoryMock.Verify(x => x.InsertSessionAsync(It.IsAny<ObservatoryActivityLogViewModel>()), Times.Never);
        }

        [TestMethod]
        public async Task TrackRequestAsync_WhenExcludedRoute_DoesNotWrite()
        {
            var repositoryMock = CreateRepositoryMock();
            var service = CreateService(repositoryMock.Object, TimeSpan.FromMinutes(1));

            await service.TrackRequestAsync("AHI\\test.user", "/users/current", HttpMethods.Get);

            repositoryMock.Verify(x => x.TryUpdateActiveSessionAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<long>()), Times.Never);
            repositoryMock.Verify(x => x.InsertSessionAsync(It.IsAny<ObservatoryActivityLogViewModel>()), Times.Never);
        }

        [TestMethod]
        public async Task TrackRequestAsync_WhenInAppNotificationRoute_DoesNotWrite()
        {
            var repositoryMock = CreateRepositoryMock();
            var service = CreateService(repositoryMock.Object, TimeSpan.FromMinutes(1));

            await service.TrackRequestAsync("AHI\\test.user", "/notifications/inapp/unread-count", HttpMethods.Get);

            repositoryMock.Verify(x => x.TryUpdateActiveSessionAsync(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<int>(),
                It.IsAny<long>()), Times.Never);
            repositoryMock.Verify(x => x.InsertSessionAsync(It.IsAny<ObservatoryActivityLogViewModel>()), Times.Never);
        }

        [TestMethod]
        public async Task GetLogsAsync_ForwardsHistoricalFlagToRepository()
        {
            var expected = new List<ObservatoryActivityLogViewModel>
            {
                new()
                {
                    Id = Guid.NewGuid().ToString("N"),
                    Username = "AHI\\test.user",
                    ModuleCode = "PTO",
                    Route = "/pto/requests",
                    Started = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    LastSeen = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    Ended = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    EndReason = "Timeout",
                    InteractionCount = 1,
                },
            };
            var repositoryMock = CreateRepositoryMock();
            repositoryMock
                .Setup(x => x.GetLogsAsync(true, 500))
                .ReturnsAsync(expected);
            var service = CreateService(repositoryMock.Object, TimeSpan.FromMinutes(1));

            var result = await service.GetLogsAsync(true);

            Assert.AreEqual(expected, result);
            repositoryMock.Verify(x => x.FinalizeTimedOutSessionsAsync(It.IsAny<long>(), It.IsAny<long>()), Times.Once);
            repositoryMock.Verify(x => x.GetLogsAsync(true, 500), Times.Once);
        }

        private static Mock<IObservatoryActivityRepository> CreateRepositoryMock()
        {
            var repositoryMock = new Mock<IObservatoryActivityRepository>();
            repositoryMock
                .Setup(x => x.FinalizeTimedOutSessionsAsync(It.IsAny<long>(), It.IsAny<long>()))
                .Returns(Task.CompletedTask);
            repositoryMock
                .Setup(x => x.EndSessionsForOtherModulesAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);
            repositoryMock
                .Setup(x => x.InsertSessionAsync(It.IsAny<ObservatoryActivityLogViewModel>()))
                .Returns(Task.CompletedTask);

            return repositoryMock;
        }

        private static ObservatoryActivityService CreateService(
            IObservatoryActivityRepository repository,
            TimeSpan timeout)
        {
            var modules = new List<IModule>
            {
                new FakeModule("/pto", "PTO", "PTO"),
                new FakeModule("/notifications", "Notifications", "Notifications"),
                new FakeModule("/users", "CurrentUser", "Current User"),
                new FakeModule("/observatory", "Observatory", "Observatory")
            };

            return new ObservatoryActivityService(new FakeModuleRegistry(modules), repository, timeout);
        }

        private sealed class FakeModuleRegistry : IModuleRegistry
        {
            private readonly List<IModule> _modules;

            public FakeModuleRegistry(List<IModule> modules)
            {
                _modules = modules;
            }

            public IEnumerable<IModule> GetAllModules()
            {
                return _modules;
            }

            public IModule? GetByCode(string moduleCode)
            {
                return _modules.FirstOrDefault(x => x.ModuleCode.Equals(moduleCode, StringComparison.OrdinalIgnoreCase));
            }
        }

        private sealed class FakeModule : IModule
        {
            public FakeModule(string rootPath, string moduleCode, string displayName)
            {
                RootPath = rootPath;
                ModuleCode = moduleCode;
                DisplayName = displayName;
            }

            public string RootPath { get; }
            public string ModuleCode { get; }
            public string DisplayName { get; }
            public ModuleRoleType[] RoleTypes => [ModuleRoleType.User];

            public void Initialize(
                IHostApplicationBuilder builder,
                IConfigurationService configurationService,
                IModuleSecurityService moduleSecurityService)
            {
            }

            public void Configure(WebApplication app)
            {
            }
        }
    }
}
