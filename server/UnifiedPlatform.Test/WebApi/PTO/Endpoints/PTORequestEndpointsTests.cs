using System.Security.Claims;
using System.Security.Principal;
using Microsoft.AspNetCore.Http;
using Moq;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.WebApi.Files.Services;
using UnifiedPlatform.WebApi.Files.ViewModels;
using UnifiedPlatform.WebApi.PTO.Endpoints;
using UnifiedPlatform.WebApi.PTO.Services;
using UnifiedPlatform.WebApi.PTO.ViewModels;

namespace UnifiedPlatform.Test.WebApi.PTO.Endpoints
{
    [TestClass]
    public class PTORequestEndpointsTests
    {
        private Mock<IRequestsService> _mockRequestsService = null!;
        private Mock<IEmployeesService> _mockEmployeesService = null!;
        private Mock<IFileService> _mockFileService = null!;
        private Mock<ICalendarService> _mockCalendarService = null!;
        private Mock<IEmailService> _mockEmailService = null!;
        private Mock<HttpContext> _mockHttpContext = null!;
        private Mock<HttpRequest> _mockHttpRequest = null!;
        private Mock<IFormCollection> _mockFormCollection = null!;

        [TestInitialize]
        public void Initialize()
        {
            _mockRequestsService = new Mock<IRequestsService>();
            _mockEmployeesService = new Mock<IEmployeesService>();
            _mockFileService = new Mock<IFileService>();
            _mockCalendarService = new Mock<ICalendarService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockHttpContext = new Mock<HttpContext>();
            _mockHttpRequest = new Mock<HttpRequest>();
            _mockFormCollection = new Mock<IFormCollection>();
        }


        private PTORequest CreateTestPTORequest(int id = 1)
        {
            return new PTORequest
            {
                Id = id,
                EmployeeNumber = "12345",
                FirstName = "John",
                LastName = "Doe",
                SupervisorNumber = "67890",
                SupervisorFirstName = "Jane",
                SupervisorLastName = "Smith",
                RequestDate = DateTime.Now,
                StartDate = DateTime.Now.AddDays(7),
                EndDate = DateTime.Now.AddDays(9),
                TotalHours = 24,
                EmployeeNotes = "Test vacation",
                IsApproved = false,
                ApprovedBy = string.Empty,
                DeletedBy = string.Empty
            };
        }

        private PTOEmployee CreateTestPTOEmployee(string employeeNumber = "12345")
        {
            return new PTOEmployee
            {
                EmployeeNumber = employeeNumber,
                FirstName = "John",
                LastName = "Doe",
                Email = "john.doe@example.com",
                SupervisorNumber = "67890",
                SupervisorFirstName = "Jane",
                SupervisorLastName = "Smith",
                Status = "Active",
                Office = "Main",
                PTOAccrualRate = 0.0f,
                PTOBalance = 80.0f,
                YTDPTOTaken = 20.0f,
                YTDPTOStandard = 0.0f,
                YTDPTOOther = 0.0f,
                YTDHolidaysTaken = 0.0f,
                PTOTaken3Months = 10.0f,
                UtilizationTarget = 85.0f,
                UtilizationActual = 80.0f,
                UtilizationDelta = -5.0f,
                PTOPercentOfStandard = 100.0f
            };
        }

        private void SetupMockHttpContext(string username = "testuser")
        {
            var identity = new Mock<IIdentity>();
            identity.Setup(i => i.Name).Returns($"AHI\\{username}");
            identity.Setup(i => i.IsAuthenticated).Returns(true);

            var claimsPrincipal = new Mock<ClaimsPrincipal>();
            claimsPrincipal.Setup(cp => cp.Identity).Returns(identity.Object);

            _mockHttpContext.Setup(c => c.User).Returns(claimsPrincipal.Object);
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            var identity = new Mock<IIdentity>();
            identity.Setup(i => i.Name).Returns((string?)null);
            var claimsPrincipal = new Mock<ClaimsPrincipal>();
            claimsPrincipal.Setup(cp => cp.Identity).Returns(identity.Object);
            _mockHttpContext.Setup(c => c.User).Returns(claimsPrincipal.Object);

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            // Check if result is an IResult and verify it's not an Ok result
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenRequestDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            SetupMockHttpContext();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((PTORequest?)null);

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("NotFound"), $"Expected NotFound result, got {resultString}");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenUserIsNotAuthorizedToAccessRequest_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(request);
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>()))
                .ReturnsAsync(false);

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenRequestExistsAndUserIsAuthorized_ReturnsOkWithRequest()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(1))
                .ReturnsAsync(request);
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Ok"), $"Expected Ok result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAttachmentsById_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            var identity = new Mock<IIdentity>();
            identity.Setup(i => i.Name).Returns((string?)null);
            var claimsPrincipal = new Mock<ClaimsPrincipal>();
            claimsPrincipal.Setup(cp => cp.Identity).Returns(identity.Object);
            _mockHttpContext.Setup(c => c.User).Returns(claimsPrincipal.Object);

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAttachmentsById_WhenRequestDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            SetupMockHttpContext();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((PTORequest?)null);

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("NotFound"), $"Expected NotFound result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAttachmentsById_WhenUserIsAuthorized_ReturnsAttachments()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            var attachments = new List<FileAttachmentViewModel>
            {
                new FileAttachmentViewModel
                {
                    Id = 1,
                    UniqueId = Guid.NewGuid(),
                    FileName = "test.pdf",
                    ContentType = "application/pdf",
                    AzureUri = "https://example.com/test.pdf"
                }
            };

            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(1)).ReturnsAsync(request);
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRequestsService.Setup(x => x.GetAttachmentsByRequestIdAsync(1))
                .ReturnsAsync(attachments);

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Ok"), $"Expected Ok result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAllScheduledRequests_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            var identity = new Mock<IIdentity>();
            identity.Setup(i => i.Name).Returns((string?)null);
            var claimsPrincipal = new Mock<ClaimsPrincipal>();
            claimsPrincipal.Setup(cp => cp.Identity).Returns(identity.Object);
            _mockHttpContext.Setup(c => c.User).Returns(claimsPrincipal.Object);

            // Act
            var result = await PTORequestEndpoints.GetAllScheduledRequests(
                _mockRequestsService.Object,
                _mockEmployeesService.Object,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAllScheduledRequests_WhenUserIsNotAdmin_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockHttpContext();
            var employee = CreateTestPTOEmployee();
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(employee);
            _mockEmployeesService.Setup(x => x.EmployeeIsAdminAsync(It.IsAny<string>()))
                .ReturnsAsync(false);

            // Act
            var result = await PTORequestEndpoints.GetAllScheduledRequests(
                _mockRequestsService.Object,
                _mockEmployeesService.Object,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAllScheduledRequests_WhenUserIsAdmin_ReturnsAllScheduledRequests()
        {
            // Arrange
            SetupMockHttpContext();
            var employee = CreateTestPTOEmployee();
            var requests = new List<PTORequest>
            {
                CreateTestPTORequest(1),
                CreateTestPTORequest(2)
            };

            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(employee);
            _mockEmployeesService.Setup(x => x.EmployeeIsAdminAsync(It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRequestsService.Setup(x => x.GetAllScheduledRequestsAsync())
                .ReturnsAsync(requests);

            // Act
            var result = await PTORequestEndpoints.GetAllScheduledRequests(
                _mockRequestsService.Object,
                _mockEmployeesService.Object,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Ok"), $"Expected Ok result, got {resultString}");
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeeRequests_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            var identity = new Mock<IIdentity>();
            identity.Setup(i => i.Name).Returns((string?)null);
            var claimsPrincipal = new Mock<ClaimsPrincipal>();
            claimsPrincipal.Setup(cp => cp.Identity).Returns(identity.Object);
            _mockHttpContext.Setup(c => c.User).Returns(claimsPrincipal.Object);

            // Act
            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeeRequests(
                _mockRequestsService.Object,
                "12345",
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeeRequests_WhenUserIsAuthorized_ReturnsApprovedRequests()
        {
            // Arrange
            SetupMockHttpContext();
            var approvedRequest = CreateTestPTORequest(1);
            approvedRequest.IsApproved = true;
            var requests = new List<PTORequest> { approvedRequest };

            _mockRequestsService.Setup(x => x.GetApprovedUpcomingEmployeeRequestsAsync("12345"))
                .ReturnsAsync(requests);
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeeRequests(
                _mockRequestsService.Object,
                "12345",
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Ok"), $"Expected Ok result, got {resultString}");
        }

        [TestMethod]
        public async Task GetHolidays_ReturnsAllHolidays()
        {
            // Arrange
            var holidays = new List<PTOHoliday>
            {
                new PTOHoliday
                {
                    HolidayID = "1",
                    HolidayDate = new DateTime(2024, 12, 25),
                    Description = "Christmas",
                    Type = "Holiday",
                    Company = "Company1"
                },
                new PTOHoliday
                {
                    HolidayID = "2",
                    HolidayDate = new DateTime(2024, 1, 1),
                    Description = "New Year's Day",
                    Type = "Holiday",
                    Company = "Company1"
                }
            };

            _mockRequestsService.Setup(x => x.GetHolidaysAsync())
                .ReturnsAsync(holidays);

            // Act
            var result = await PTORequestEndpoints.GetHolidays(_mockRequestsService.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Ok"), $"Expected Ok result, got {resultString}");
        }

        [TestMethod]
        public async Task ApprovePTORequest_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            var identity = new Mock<IIdentity>();
            identity.Setup(i => i.Name).Returns((string?)null);
            var claimsPrincipal = new Mock<ClaimsPrincipal>();
            claimsPrincipal.Setup(cp => cp.Identity).Returns(identity.Object);
            _mockHttpContext.Setup(c => c.User).Returns(claimsPrincipal.Object);

            var request = CreateTestPTORequest();

            // Act
            var result = await PTORequestEndpoints.ApprovePTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task ApprovePTORequest_WhenUserIsNotAuthorized_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>()))
                .ReturnsAsync(false);

            // Act
            var result = await PTORequestEndpoints.ApprovePTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task ApprovePTORequest_WhenUserIsAuthorized_ApprovesRequestAndReturnsOk()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            var currentUser = CreateTestPTOEmployee();
            var eventId = "test-event-id";

            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(currentUser);
            _mockRequestsService.Setup(x => x.GetEventIdByRequestIdAsync(It.IsAny<int>()))
                .ReturnsAsync(eventId);
            _mockRequestsService.Setup(x => x.ApproveRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);
            _mockCalendarService.Setup(x => x.UpdateEventShowAsToBusyAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await PTORequestEndpoints.ApprovePTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Ok"), $"Expected Ok result, got {resultString}");
            _mockRequestsService.Verify(x => x.ApproveRequestAsync(
                It.IsAny<PTORequest>(),
                It.IsAny<string>(),
                It.IsAny<string>()), Times.Once);
            _mockCalendarService.Verify(x => x.UpdateEventShowAsToBusyAsync(
                It.IsAny<string>(),
                It.IsAny<string>()), Times.Once);
        }

        [TestMethod]
        public async Task DenyPTORequest_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            var identity = new Mock<IIdentity>();
            identity.Setup(i => i.Name).Returns((string?)null);
            var claimsPrincipal = new Mock<ClaimsPrincipal>();
            claimsPrincipal.Setup(cp => cp.Identity).Returns(identity.Object);
            _mockHttpContext.Setup(c => c.User).Returns(claimsPrincipal.Object);

            var request = CreateTestPTORequest();

            // Act
            var result = await PTORequestEndpoints.DenyPTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Unauthorized"), $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task DenyPTORequest_WhenUserIsAuthorized_DeniesRequestAndDeletesEvent()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            var currentUser = CreateTestPTOEmployee();
            var eventId = "test-event-id";

            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(currentUser);
            _mockRequestsService.Setup(x => x.GetEventIdByRequestIdAsync(It.IsAny<int>()))
                .ReturnsAsync(eventId);
            _mockRequestsService.Setup(x => x.DenyRequestAsync(It.IsAny<PTORequest>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);
            _mockCalendarService.Setup(x => x.DeleteEventAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);
            _mockRequestsService.Setup(x => x.RemoveEventFromRequestAsync(It.IsAny<string>(), It.IsAny<int>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await PTORequestEndpoints.DenyPTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.IsTrue(resultString.Contains("Ok"), $"Expected Ok result, got {resultString}");
            _mockRequestsService.Verify(x => x.DenyRequestAsync(
                It.IsAny<PTORequest>(),
                It.IsAny<string>(),
                It.IsAny<string>()), Times.Once);
            _mockCalendarService.Verify(x => x.DeleteEventAsync(
                It.IsAny<string>(),
                It.IsAny<string>()), Times.Once);
            _mockRequestsService.Verify(x => x.RemoveEventFromRequestAsync(
                It.IsAny<string>(),
                It.IsAny<int>()), Times.Once);
        }

        private EmailService GetEmailService()
        {
            return new EmailService(
                _mockEmailService.Object,
                _mockEmployeesService.Object,
                _mockRequestsService.Object,
                _mockFileService.Object
            );
        }
    }
}
