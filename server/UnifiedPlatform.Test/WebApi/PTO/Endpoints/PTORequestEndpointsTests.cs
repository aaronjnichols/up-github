using System.Security.Claims;
using System.Security.Principal;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;
using UnifiedPlatform.Models.PTOSchema;
using UnifiedPlatform.Models.Services;
using UnifiedPlatform.WebApi.Modules.PTO;
using UnifiedPlatform.WebApi.Modules.PTO.Services;
using UnifiedPlatform.WebApi.Modules.PTO.ViewModels;

namespace UnifiedPlatform.Test.WebApi.PTO.Endpoints
{
    [TestClass]
    public class PTORequestEndpointsTests
    {
        private Mock<HttpContext> _mockHttpContext = null!;
        private Mock<ICalendarService> _mockCalendarService = null!;
        private Mock<IClaimsService> _mockClaimsService = null!;
        private Mock<ICurrentUserService> _mockCurrentUserService = null!;
        private Mock<IEmailService> _mockEmailService = null!;
        private Mock<IEmployeesService> _mockEmployeesService = null!;
        private Mock<IFileService> _mockFileService = null!;
        private Mock<IHostEnvironment> _mockHostEnvironment = null!;
        private Mock<IRequestsService> _mockRequestsService = null!;

        [TestInitialize]
        public void Initialize()
        {
            _mockCalendarService = new Mock<ICalendarService>();
            _mockClaimsService = new Mock<IClaimsService>();
            _mockCurrentUserService = new Mock<ICurrentUserService>();
            _mockEmailService = new Mock<IEmailService>();
            _mockEmployeesService = new Mock<IEmployeesService>();
            _mockFileService = new Mock<IFileService>();
            _mockHostEnvironment = new Mock<IHostEnvironment>();
            _mockHttpContext = new Mock<HttpContext>();
            _mockRequestsService = new Mock<IRequestsService>();
        }


        private PTORequestViewModel CreateTestPTORequest(int id = 1)
        {
            return new PTORequestViewModel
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
            _mockRequestsService
                .Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(CreateTestPTORequest());

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            // Check if result is an IResult and verify it's not an Ok result
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenRequestDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            SetupMockHttpContext();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((PTORequestViewModel?)null);

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("NotFound", resultString, $"Expected NotFound result, got {resultString}");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenUserIsNotAuthorizedToAccessRequest_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(request);
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(false);

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenRequestExistsAndUserIsAuthorized_ReturnsOkWithRequest()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(1))
                .ReturnsAsync(request);
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Ok", resultString, $"Expected Ok result, got {resultString}");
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
            _mockRequestsService
                .Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(CreateTestPTORequest());

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAttachmentsById_WhenRequestDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            SetupMockHttpContext();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync((PTORequestViewModel?)null);

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("NotFound", resultString, $"Expected NotFound result, got {resultString}");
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
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRequestsService.Setup(x => x.GetAttachmentsByRequestIdAsync(1))
                .ReturnsAsync(attachments);

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Ok", resultString, $"Expected Ok result, got {resultString}");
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
                _mockClaimsService.Object,
                _mockCurrentUserService.Object,
                _mockEmployeesService.Object,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAllScheduledRequests_WhenUserIsNotAdmin_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockHttpContext();
            var employee = CreateTestPTOEmployee();
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(employee);
            _mockClaimsService.Setup(x => x.HasClaimAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(false);

            // Act
            var result = await PTORequestEndpoints.GetAllScheduledRequests(
                _mockRequestsService.Object,
                _mockClaimsService.Object,
                _mockCurrentUserService.Object,
                _mockEmployeesService.Object,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetAllScheduledRequests_WhenUserIsAdmin_ReturnsAllScheduledRequests()
        {
            // Arrange
            SetupMockHttpContext();
            var employee = CreateTestPTOEmployee();
            var requests = new List<PTORequestViewModel>
            {
                CreateTestPTORequest(1),
                CreateTestPTORequest(2)
            };

            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(employee);
            _mockClaimsService.Setup(x => x.HasClaimAsync(It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockRequestsService.Setup(x => x.GetAllScheduledRequestsAsync())
                .ReturnsAsync(requests);

            // Act
            var result = await PTORequestEndpoints.GetAllScheduledRequests(
                _mockRequestsService.Object,
                _mockClaimsService.Object,
                _mockCurrentUserService.Object,
                _mockEmployeesService.Object,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Ok", resultString, $"Expected Ok result, got {resultString}");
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
            _mockRequestsService
                .Setup(x => x.GetApprovedUpcomingEmployeeRequestsAsync(It.IsAny<string>()))
                .ReturnsAsync(new List<PTORequestViewModel>()
                {
                    CreateTestPTORequest()
                });

            // Act
            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeeRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                "12345",
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeeRequests_WhenUserIsAuthorized_ReturnsApprovedRequests()
        {
            // Arrange
            SetupMockHttpContext();
            var approvedRequest = CreateTestPTORequest(1);
            approvedRequest.IsApproved = true;
            var requests = new List<PTORequestViewModel> { approvedRequest };

            _mockRequestsService.Setup(x => x.GetApprovedUpcomingEmployeeRequestsAsync("12345"))
                .ReturnsAsync(requests);
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(true);

            // Act
            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeeRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                "12345",
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Ok", resultString, $"Expected Ok result, got {resultString}");
        }

        [TestMethod]
        public async Task GetHolidays_ReturnsAllHolidays()
        {
            // Arrange
            var holidays = new List<PtoHoliday>
            {
                new PtoHoliday
                {
                    Id = 1,
                    Date = new DateOnly(2024, 12, 25),
                    Name = "Christmas Day",
                    Notes = "Notes"
                },
                new PtoHoliday
                {
                    Id = 2,
                    Date = new DateOnly(2024, 1, 1),
                    Name = "New Year's Day",
                    Notes = "Notes"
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
            Assert.Contains("Ok", resultString, $"Expected Ok result, got {resultString}");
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
                _mockCurrentUserService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task ApprovePTORequest_WhenUserIsNotAuthorized_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(false);

            // Act
            var result = await PTORequestEndpoints.ApprovePTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task ApprovePTORequest_WhenUserIsAuthorized_ApprovesRequestAndReturnsOk()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            var currentUser = CreateTestPTOEmployee();
            var eventId = "test-event-id";

            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(currentUser);
            _mockRequestsService.Setup(x => x.GetEventIdByRequestIdAsync(It.IsAny<int>()))
                .ReturnsAsync(eventId);
            _mockRequestsService.Setup(x => x.ApproveRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);
            _mockCalendarService.Setup(x => x.UpdateEventShowAsToBusyAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await PTORequestEndpoints.ApprovePTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Ok", resultString, $"Expected Ok result, got {resultString}");
            _mockRequestsService.Verify(x => x.ApproveRequestAsync(
                It.IsAny<PTORequestViewModel>(),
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
                _mockCurrentUserService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Unauthorized", resultString, $"Expected Unauthorized result, got {resultString}");
        }

        [TestMethod]
        public async Task DenyPTORequest_WhenUserIsAuthorized_DeniesRequestAndDeletesEvent()
        {
            // Arrange
            SetupMockHttpContext();
            var request = CreateTestPTORequest();
            var currentUser = CreateTestPTOEmployee();
            var eventId = "test-event-id";

            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(true);
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(currentUser);
            _mockRequestsService.Setup(x => x.GetEventIdByRequestIdAsync(It.IsAny<int>()))
                .ReturnsAsync(eventId);
            _mockRequestsService.Setup(x => x.DenyRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>(), It.IsAny<string>()))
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
                _mockCurrentUserService.Object,
                GetEmailService(),
                request,
                _mockHttpContext.Object);

            // Assert
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var resultString = result.GetType().Name;
            Assert.Contains("Ok", resultString, $"Expected Ok result, got {resultString}");
            _mockRequestsService.Verify(x => x.DenyRequestAsync(
                It.IsAny<PTORequestViewModel>(),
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
                _mockFileService.Object,
                _mockHostEnvironment.Object
            );
        }
    }
}
