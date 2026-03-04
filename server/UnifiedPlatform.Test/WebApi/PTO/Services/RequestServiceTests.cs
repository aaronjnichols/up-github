using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.PTO.Services;

namespace UnifiedPlatform.Test.WebApi.PTO.Services
{
    [TestClass]
    public class RequestServiceTests
    {
        private Mock<IConfigurationService> _mockConfigurationService = null!;
        private Mock<IEmployeesService> _mockEmployeesService = null!;
        private Mock<IClaimsService> _mockClaimsService = null!;
        private Mock<ICurrentUserService> _mockCurrentUserService = null!;
        private Mock<IGraphServiceClientWrapper> _mockGraphServiceClientWrapper = null!;
        private Mock<IMemoryCache> _mockMemoryCache = null!;
        private UnifiedPlatformDataContext _dbContext = null!;

        [TestInitialize]
        public void Initialize()
        {
            _mockConfigurationService = new Mock<IConfigurationService>();
            _mockConfigurationService.Setup(x => x.BIConnectionString).Returns("Server=.;Database=Test;");

            _mockEmployeesService = new Mock<IEmployeesService>();
            _mockClaimsService = new Mock<IClaimsService>();
            _mockCurrentUserService = new Mock<ICurrentUserService>();
            _mockGraphServiceClientWrapper = new Mock<IGraphServiceClientWrapper>();
            _mockMemoryCache = new Mock<IMemoryCache>();

            var options = new DbContextOptionsBuilder<UnifiedPlatformDataContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _dbContext = new UnifiedPlatformDataContext(options);
        }

        [TestCleanup]
        public void Cleanup()
        {
            _dbContext.Dispose();
        }

        [TestMethod]
        public void IsEventAllDay_ReturnsFalse_WhenEndDateEqualsStartDate()
        {
            var date = new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero);

            Assert.IsFalse(RequestsService.IsEventAllDay(date, date));
        }

        [TestMethod]
        public void IsEventAllDay_ReturnsFalse_WhenEndDateIsBeforeStartDate()
        {
            var start = new DateTimeOffset(2024, 1, 15, 14, 0, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero);

            Assert.IsFalse(RequestsService.IsEventAllDay(start, end));
        }

        [TestMethod]
        public void IsEventAllDay_ReturnsFalse_WhenDurationIsLessThanNineHours()
        {
            // 8 hours apart on the same day
            var start = new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2024, 1, 15, 20, 0, 0, TimeSpan.Zero);

            Assert.IsFalse(RequestsService.IsEventAllDay(start, end));
        }

        [TestMethod]
        public void IsEventAllDay_ReturnsFalse_WhenStartAndEndAreOnDifferentDays()
        {
            // 24 hours apart spanning two calendar days
            var start = new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2024, 1, 16, 12, 0, 0, TimeSpan.Zero);

            Assert.IsFalse(RequestsService.IsEventAllDay(start, end));
        }

        [TestMethod]
        public void IsEventAllDay_ReturnsTrue_WhenDurationIsExactlyNineHours_AndSameDay()
        {
            var start = new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2024, 1, 15, 21, 0, 0, TimeSpan.Zero);

            Assert.IsTrue(RequestsService.IsEventAllDay(start, end));
        }

        [TestMethod]
        public void IsEventAllDay_ReturnsTrue_WhenDurationIsMoreThanNineHours_AndSameDay()
        {
            // 10 hours apart on the same day
            var start = new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero);
            var end = new DateTimeOffset(2024, 1, 15, 22, 0, 0, TimeSpan.Zero);

            Assert.IsTrue(RequestsService.IsEventAllDay(start, end));
        }
    }
}
