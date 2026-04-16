using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Graph.Models;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Results;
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
        private Mock<ICalendarService> _mockCalendarService = null!;
        private Mock<IClaimsService> _mockClaimsService = null!;
        private Mock<ICurrentUserService> _mockCurrentUserService = null!;
        private Mock<IEmailService> _mockEmailService = null!;
        private Mock<IEmployeesService> _mockEmployeesService = null!;
        private Mock<IFileService> _mockFileService = null!;
        private Mock<IHostEnvironment> _mockHostEnvironment = null!;
        private Mock<IRequestsService> _mockRequestsService = null!;
        private Mock<IConfiguration> _mockConfiguration = null!;
        private Mock<IUserService> _mockUserService = null!;
        private Mock<IGraphServiceClientWrapper> _mockGraphServiceClientWrapper = null!;
        private Mock<ILoggingService> _mockLoggingService = null!;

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
            _mockRequestsService = new Mock<IRequestsService>();
            _mockConfiguration = new Mock<IConfiguration>();
            _mockUserService = new Mock<IUserService>();
            _mockGraphServiceClientWrapper = new Mock<IGraphServiceClientWrapper>();
            _mockLoggingService = new Mock<ILoggingService>();

            _mockConfiguration.Setup(x => x["EmailConfig:AdminEmail"]).Returns("test-admin@atwell.com");
            _mockRequestsService.Setup(x => x.GetAttachmentsByRequestIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<IEnumerable<FileAttachmentViewModel>>.Success(Enumerable.Empty<FileAttachmentViewModel>()));
            _mockFileService.Setup(x => x.AttachFilesToEmailAsync(It.IsAny<string>(), It.IsAny<Message>(), It.IsAny<List<FileAttachmentViewModel>>()))
                .ReturnsAsync((string _, Message msg, List<FileAttachmentViewModel> _) => msg);
            _mockEmailService.Setup(x => x.SendEmailAsync(It.IsAny<string>(), It.IsAny<Message>(), It.IsAny<List<string>>()))
                .Returns(Task.CompletedTask);
            _mockEmployeesService.Setup(x => x.GetDelegatesAsync())
                .ReturnsAsync(Result<IEnumerable<PTODelegate>>.Success(Enumerable.Empty<PTODelegate>()));
            _mockEmployeesService.Setup(x => x.GetAssociationSupervisorNumbersAsync(It.IsAny<string>()))
                .ReturnsAsync(Result<IEnumerable<string>>.Success(Enumerable.Empty<string>()));
            _mockEmployeesService.Setup(x => x.GetDirectlySupervisedEmployeesAsync(It.IsAny<string>()))
                .ReturnsAsync(Result<IEnumerable<PTOEmployee>>.Success(Enumerable.Empty<PTOEmployee>()));
            _mockHostEnvironment.Setup(x => x.EnvironmentName).Returns("Development");
            _mockUserService.Setup(x => x.GetUserIdAsync(It.IsAny<string>())).ReturnsAsync((string?)null);
            _mockGraphServiceClientWrapper.Setup(x => x.GetMailboxSettingsAsync(It.IsAny<string>())).ReturnsAsync((MailboxSettings?)null);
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
                RequestDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                StartDate = DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeMilliseconds(),
                EndDate = DateTimeOffset.UtcNow.AddDays(9).ToUnixTimeMilliseconds(),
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

        private void SetupMockCurrentUser(string username = "testuser")
        {
            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns(username);
        }

        private void SetupMockCurrentUserUnauthenticated()
        {
            _mockCurrentUserService.Setup(x => x.GetCurrentUser()).Returns((string?)null!);
        }

        private static void AssertResultContains(IResult result, params string[] expectedSubstrings)
        {
            Assert.IsNotNull(result);
            Assert.IsInstanceOfType(result, typeof(IResult));
            var statusCodeResult = result as IStatusCodeHttpResult;
            var expectedStatusCodes = expectedSubstrings
                .Select(ToExpectedStatusCode)
                .Where(code => code.HasValue)
                .Select(code => code!.Value)
                .Distinct()
                .ToList();

            if (statusCodeResult is not null && expectedStatusCodes.Count > 0)
            {
                var statusCode = statusCodeResult.StatusCode ?? 0;
                Assert.IsTrue(
                    expectedStatusCodes.Contains(statusCode),
                    $"Expected status code to be one of [{string.Join(", ", expectedStatusCodes)}], got {statusCode} ({result.GetType().Name}).");
                return;
            }

            var resultString = result.GetType().Name;
            var containsAny = expectedSubstrings.Any(s => resultString.Contains(s, StringComparison.Ordinal));
            Assert.IsTrue(containsAny, $"Expected result type to contain one of [{string.Join(", ", expectedSubstrings)}], got {resultString}");
        }

        private static int? ToExpectedStatusCode(string keyword)
        {
            return keyword switch
            {
                "Ok" => StatusCodes.Status200OK,
                "Created" => StatusCodes.Status201Created,
                "NoContent" => StatusCodes.Status204NoContent,
                "BadRequest" => StatusCodes.Status400BadRequest,
                "Unauthorized" => StatusCodes.Status401Unauthorized,
                "Forbid" => StatusCodes.Status403Forbidden,
                "NotFound" => StatusCodes.Status404NotFound,
                "Conflict" => StatusCodes.Status409Conflict,
                _ => null
            };
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockCurrentUserUnauthenticated();
            _mockRequestsService
                .Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(CreateTestPTORequest()));
            _mockRequestsService
                .Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Failure(Error.Validation("Username is required.")));

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1);

            // Assert
            AssertResultContains(result, "Unauthorized", "NotFound");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenRequestDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            SetupMockCurrentUser();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<PTORequestViewModel>.Failure(Error.NotFound("PTO Request", 1)));

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1);

            // Assert
            AssertResultContains(result, "NotFound");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenUserIsNotAuthorizedToAccessRequest_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockCurrentUser();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(request));
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(false));

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1);

            // Assert
            AssertResultContains(result, "Unauthorized");
        }

        [TestMethod]
        public async Task GetPTORequestById_WhenRequestExistsAndUserIsAuthorized_ReturnsOkWithRequest()
        {
            // Arrange
            SetupMockCurrentUser();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(1))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(request));
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));

            // Act
            var result = await PTORequestEndpoints.GetPTORequestById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1);

            // Assert
            AssertResultContains(result, "Ok");
        }

        [TestMethod]
        public async Task GetAttachmentsById_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockCurrentUserUnauthenticated();
            _mockRequestsService
                .Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(CreateTestPTORequest()));
            _mockRequestsService
                .Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Failure(Error.Validation("Username is required.")));

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1);

            // Assert
            AssertResultContains(result, "Unauthorized", "NotFound");
        }

        [TestMethod]
        public async Task GetAttachmentsById_WhenRequestDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            SetupMockCurrentUser();
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<PTORequestViewModel>.Failure(Error.NotFound("PTO Request", 1)));

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1);

            // Assert
            AssertResultContains(result, "NotFound");
        }

        [TestMethod]
        public async Task GetAttachmentsById_WhenUserIsAuthorized_ReturnsAttachments()
        {
            // Arrange
            SetupMockCurrentUser();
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

            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(1))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(request));
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));
            _mockRequestsService.Setup(x => x.GetAttachmentsByRequestIdAsync(1))
                .ReturnsAsync(Result<IEnumerable<FileAttachmentViewModel>>.Success(attachments));

            // Act
            var result = await PTORequestEndpoints.GetAttachmentsById(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                1);

            // Assert
            AssertResultContains(result, "Ok");
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeesRequests_WithSelfScope_WhenUserIsNotAuthenticated_ReturnsForbidden()
        {
            // Arrange
            SetupMockCurrentUserUnauthenticated();
            _mockRequestsService
                .Setup(x => x.GetApprovedUpcomingEmployeesRequestsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(Result<IEnumerable<PTORequestViewModel>>.Success(new List<PTORequestViewModel>
                {
                    CreateTestPTORequest()
                }));
            _mockRequestsService
                .Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Failure(Error.Validation("Username is required.")));

            // Act
            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeesRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                new PTOEmployee.PTOEmployeeIdsRequestViewModel
                {
                    Ids = ["12345"],
                    Scope = "self"
                });

            // Assert
            AssertResultContains(result, "Forbid");
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeesRequests_WithTeamScope_UsesTeamAccessCheck()
        {
            // Arrange
            SetupMockCurrentUser();
            var approvedRequest = CreateTestPTORequest(1);
            approvedRequest.IsApproved = true;
            var requests = new List<PTORequestViewModel> { approvedRequest };

            _mockRequestsService.Setup(x => x.GetApprovedUpcomingEmployeesRequestsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(Result<IEnumerable<PTORequestViewModel>>.Success(requests));
            _mockRequestsService.Setup(x => x.CanUserAccessTeamRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));

            // Act
            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeesRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                new PTOEmployee.PTOEmployeeIdsRequestViewModel
                {
                    Ids = ["12345"],
                    Scope = "team"
                });

            // Assert
            AssertResultContains(result, "Ok");
            _mockRequestsService.Verify(x => x.CanUserAccessTeamRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()), Times.Once);
            _mockRequestsService.Verify(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeesRequests_WithSelfScope_WhenUserIsAuthorized_ReturnsApprovedRequests()
        {
            // Arrange
            SetupMockCurrentUser();
            var approvedRequest = CreateTestPTORequest(1);
            approvedRequest.IsApproved = true;
            var requests = new List<PTORequestViewModel> { approvedRequest };

            _mockRequestsService.Setup(x => x.GetApprovedUpcomingEmployeesRequestsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(Result<IEnumerable<PTORequestViewModel>>.Success(requests));
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));

            // Act
            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeesRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                new PTOEmployee.PTOEmployeeIdsRequestViewModel
                {
                    Ids = ["12345"],
                    Scope = "self"
                });

            // Assert
            AssertResultContains(result, "Ok");
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeesRequests_WithTeamScope_UsesAnyAuthorizedRequest()
        {
            SetupMockCurrentUser();
            var firstRequest = CreateTestPTORequest(1);
            firstRequest.IsApproved = true;
            var secondRequest = CreateTestPTORequest(2);
            secondRequest.EmployeeNumber = "67890";
            secondRequest.IsApproved = true;
            var requests = new List<PTORequestViewModel> { firstRequest, secondRequest };

            _mockRequestsService.Setup(x => x.GetApprovedUpcomingEmployeesRequestsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(Result<IEnumerable<PTORequestViewModel>>.Success(requests));
            _mockRequestsService.Setup(x => x.CanUserAccessTeamRequestAsync(It.Is<PTORequestViewModel>(r => r.Id == 1), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(false));
            _mockRequestsService.Setup(x => x.CanUserAccessTeamRequestAsync(It.Is<PTORequestViewModel>(r => r.Id == 2), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));

            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeesRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                new PTOEmployee.PTOEmployeeIdsRequestViewModel
                {
                    Ids = ["12345", "67890"],
                    Scope = "team"
                });

            AssertResultContains(result, "Ok");
            _mockRequestsService.Verify(x => x.CanUserAccessTeamRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()), Times.Exactly(2));
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeesRequests_WithTeamScope_WhenNoRequestsAreAuthorized_ReturnsForbidden()
        {
            SetupMockCurrentUser();
            var approvedRequest = CreateTestPTORequest(1);
            approvedRequest.IsApproved = true;
            var requests = new List<PTORequestViewModel> { approvedRequest };

            _mockRequestsService.Setup(x => x.GetApprovedUpcomingEmployeesRequestsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(Result<IEnumerable<PTORequestViewModel>>.Success(requests));
            _mockRequestsService.Setup(x => x.CanUserAccessTeamRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(false));

            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeesRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                new PTOEmployee.PTOEmployeeIdsRequestViewModel
                {
                    Ids = ["12345"],
                    Scope = "team"
                });

            AssertResultContains(result, "Forbid");
        }

        [TestMethod]
        public async Task GetApprovedUpcomingEmployeesRequests_WithDirectorScope_UsesDirectorAccessCheck()
        {
            SetupMockCurrentUser();
            var approvedRequest = CreateTestPTORequest(1);
            approvedRequest.IsApproved = true;
            var requests = new List<PTORequestViewModel> { approvedRequest };

            _mockRequestsService.Setup(x => x.GetApprovedUpcomingEmployeesRequestsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(Result<IEnumerable<PTORequestViewModel>>.Success(requests));
            _mockRequestsService.Setup(x => x.CanDirectorAccessEmployeesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));

            var result = await PTORequestEndpoints.GetApprovedUpcomingEmployeesRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                new PTOEmployee.PTOEmployeeIdsRequestViewModel
                {
                    Ids = ["12345"],
                    Scope = "director"
                });

            AssertResultContains(result, "Ok");
            _mockRequestsService.Verify(x => x.CanDirectorAccessEmployeesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<string>()), Times.Once);
            _mockRequestsService.Verify(x => x.CanUserAccessTeamRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()), Times.Never);
            _mockRequestsService.Verify(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task GetPendingUpcomingEmployeesRequests_WithTeamScope_WhenNoRequestsAreAuthorized_ReturnsForbidden()
        {
            SetupMockCurrentUser();
            var pendingRequest = CreateTestPTORequest(1);
            pendingRequest.IsApproved = false;
            var requests = new List<PTORequestViewModel> { pendingRequest };

            _mockRequestsService.Setup(x => x.GetPendingUpcomingEmployeesRequestsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(Result<IEnumerable<PTORequestViewModel>>.Success(requests));
            _mockRequestsService.Setup(x => x.CanUserAccessTeamRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(false));

            var result = await PTORequestEndpoints.GetPendingUpcomingEmployeesRequests(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                new PTOEmployee.PTOEmployeeIdsRequestViewModel
                {
                    Ids = ["12345"],
                    Scope = "team"
                });

            AssertResultContains(result, "Forbid");
        }

        [TestMethod]
        public async Task GetPTOUsedYTDs_WithTeamScope_WhenNoHistoriesAreAuthorized_ReturnsForbidden()
        {
            SetupMockCurrentUser();
            var histories = new List<PTOHistory>
            {
                new PTOHistory
                {
                    Id = "1",
                    EmployeeNumber = "12345",
                    FirstName = "John",
                    LastName = "Doe",
                    Email = "john.doe@example.com",
                    TransactionDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    TimesheetComment = "Comment",
                    PTOStandard = 8
                }
            };

            _mockRequestsService.Setup(x => x.GetPTOUsedYTDsAsync(It.IsAny<string[]>()))
                .ReturnsAsync(Result<IEnumerable<PTOHistory>>.Success(histories));
            _mockRequestsService.Setup(x => x.CanUserAccessTeamHistoryAsync(It.IsAny<PTOHistory>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(false));

            var result = await PTORequestEndpoints.GetPTOUsedYTDs(
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                new PTOEmployee.PTOEmployeeIdsRequestViewModel
                {
                    Ids = ["12345"],
                    Scope = "team"
                });

            AssertResultContains(result, "Forbid");
        }

        [TestMethod]
        public async Task AddAttendeeToEvent_WhenEventMappingExists_AddsAttendeeAndReturnsOk()
        {
            SetupMockCurrentUser();
            var request = CreateTestPTORequest(7);
            var currentUser = CreateTestPTOEmployee("77777");
            var requestOwner = CreateTestPTOEmployee(request.EmployeeNumber);
            var eventId = "event-123";

            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync("testuser"))
                .ReturnsAsync(Result<PTOEmployee>.Success(currentUser));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(request.EmployeeNumber))
                .ReturnsAsync(Result<PTOEmployee>.Success(requestOwner));
            _mockRequestsService.Setup(x => x.GetEventIdByRequestIdAsync(request.Id))
                .ReturnsAsync(Result<string>.Success(eventId));
            _mockCalendarService.Setup(x => x.AddAttendeeToEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(Result.Success());

            var result = await PTORequestEndpoints.AddAttendeeToEvent(
                _mockRequestsService.Object,
                _mockEmployeesService.Object,
                _mockCalendarService.Object,
                _mockCurrentUserService.Object,
                request);

            AssertResultContains(result, "Ok");
            _mockCalendarService.Verify(
                x => x.AddAttendeeToEventAsync("testuser", eventId, currentUser.Email),
                Times.Once);
            _mockCalendarService.Verify(
                x => x.CreateEventAsync(It.IsAny<string>(), It.IsAny<CalendarEvent>()),
                Times.Never);
            _mockRequestsService.Verify(
                x => x.AddEventToRequestAsync(It.IsAny<string>(), It.IsAny<int>()),
                Times.Never);
        }

        [TestMethod]
        public async Task AddAttendeeToEvent_WhenEventMappingMissing_CreatesAndMapsEventThenAddsAttendee()
        {
            SetupMockCurrentUser();
            var request = CreateTestPTORequest(11);
            request.IsApproved = true;
            var currentUser = CreateTestPTOEmployee("88888");
            var requestOwner = CreateTestPTOEmployee(request.EmployeeNumber);
            var createdEventId = "event-created";

            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync("testuser"))
                .ReturnsAsync(Result<PTOEmployee>.Success(currentUser));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(request.EmployeeNumber))
                .ReturnsAsync(Result<PTOEmployee>.Success(requestOwner));
            _mockRequestsService.Setup(x => x.GetEventIdByRequestIdAsync(request.Id))
                .ReturnsAsync(Result<string>.Failure(Error.NotFound("Calendar Event for PTO Request", request.Id)));
            _mockRequestsService.Setup(x => x.IsEventAllDay(It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>()))
                .Returns(false);
            _mockCalendarService.Setup(x => x.CreateEventAsync(It.IsAny<string>(), It.IsAny<CalendarEvent>()))
                .ReturnsAsync(createdEventId);
            _mockRequestsService.Setup(x => x.AddEventToRequestAsync(createdEventId, request.Id))
                .ReturnsAsync(Result.Success());

            var result = await PTORequestEndpoints.AddAttendeeToEvent(
                _mockRequestsService.Object,
                _mockEmployeesService.Object,
                _mockCalendarService.Object,
                _mockCurrentUserService.Object,
                request);

            AssertResultContains(result, "Ok");
            _mockCalendarService.Verify(
                x => x.CreateEventAsync(
                    requestOwner.Email.Split("@")[0],
                    It.Is<CalendarEvent>(evt =>
                        evt.Attendees != null && evt.Attendees.Contains(currentUser.Email))),
                Times.Once);
            _mockRequestsService.Verify(
                x => x.AddEventToRequestAsync(createdEventId, request.Id),
                Times.Once);
            _mockCalendarService.Verify(
                x => x.AddAttendeeToEventAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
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
                    Date = new DateTimeOffset(new DateTime(2024, 12, 25), TimeSpan.Zero).ToUnixTimeMilliseconds(),
                    Name = "Christmas Day",
                    Notes = "Notes"
                },
                new PtoHoliday
                {
                    Id = 2,
                    Date = new DateTimeOffset(new DateTime(2024, 1, 1), TimeSpan.Zero).ToUnixTimeMilliseconds(),
                    Name = "New Year's Day",
                    Notes = "Notes"
                }
            };

            _mockRequestsService.Setup(x => x.GetHolidaysAsync())
                .ReturnsAsync(Result<IEnumerable<PtoHoliday>>.Success(holidays));

            // Act
            var result = await PTORequestEndpoints.GetHolidays(_mockRequestsService.Object);

            // Assert
            AssertResultContains(result, "Ok");
        }

        [TestMethod]
        public async Task ApprovePTORequest_WhenUserIsNotAuthenticated_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockCurrentUserUnauthenticated();
            var request = CreateTestPTORequest();
            _mockRequestsService
                .Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Failure(Error.Validation("Username is required.")));

            // Act
            var result = await PTORequestEndpoints.ApprovePTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                GetEmailService(),
                request);

            // Assert
            AssertResultContains(result, "Unauthorized");
        }

        [TestMethod]
        public async Task ApprovePTORequest_WhenUserIsNotAuthorized_ReturnsUnauthorized()
        {
            // Arrange
            SetupMockCurrentUser();
            var request = CreateTestPTORequest();
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(false));

            // Act
            var result = await PTORequestEndpoints.ApprovePTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                GetEmailService(),
                request);

            // Assert
            AssertResultContains(result, "Unauthorized");
        }

        [TestMethod]
        public async Task ApprovePTORequest_WhenUserIsAuthorized_ApprovesRequestAndReturnsOk()
        {
            // Arrange
            SetupMockCurrentUser();
            var request = CreateTestPTORequest();
            var currentUser = CreateTestPTOEmployee();
            var eventId = "test-event-id";

            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(Result<PTOEmployee>.Success(currentUser));
            _mockRequestsService.Setup(x => x.GetEventIdByRequestIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<string>.Success(eventId));
            _mockRequestsService.Setup(x => x.ApproveRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(Result.Success());
            _mockCalendarService.Setup(x => x.UpdateEventShowAsToBusyAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);

            // Act
            var result = await PTORequestEndpoints.ApprovePTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                GetEmailService(),
                request);

            // Assert
            AssertResultContains(result, "Ok");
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
            SetupMockCurrentUserUnauthenticated();
            var request = CreateTestPTORequest();
            _mockRequestsService
                .Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(request));
            _mockRequestsService
                .Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Failure(Error.Validation("Username is required.")));

            // Act
            var result = await PTORequestEndpoints.DenyPTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                GetEmailService(),
                request);

            // Assert
            AssertResultContains(result, "Unauthorized");
        }

        [TestMethod]
        public async Task DenyPTORequest_WhenUserIsAuthorized_DeniesRequestAndDeletesEvent()
        {
            // Arrange
            SetupMockCurrentUser();
            var request = CreateTestPTORequest();
            var currentUser = CreateTestPTOEmployee();
            var eventId = "test-event-id";

            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(request));
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(Result<PTOEmployee>.Success(currentUser));
            _mockRequestsService.Setup(x => x.GetEventIdByRequestIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<string>.Success(eventId));
            _mockRequestsService.Setup(x => x.DenyRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(Result.Success());
            _mockCalendarService.Setup(x => x.DeleteEventAsync(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(Task.CompletedTask);
            _mockRequestsService.Setup(x => x.RemoveEventFromRequestAsync(It.IsAny<string>(), It.IsAny<int>()))
                .ReturnsAsync(Result.Success());

            // Act
            var result = await PTORequestEndpoints.DenyPTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                GetEmailService(),
                request);

            // Assert
            AssertResultContains(result, "Ok");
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

        [TestMethod]
        public async Task DenyPTORequest_WhenApprovedDeleteRequestedByNonRequester_ReturnsForbidden()
        {
            SetupMockCurrentUser();
            var request = CreateTestPTORequest();
            request.IsApproved = true;
            request.DeletedNotes = "Deleted";
            var currentUser = CreateTestPTOEmployee("99999");
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(It.IsAny<int>()))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(request));
            _mockRequestsService.Setup(x => x.CanUserAccessRequestAsync(It.IsAny<PTORequestViewModel>(), It.IsAny<string>()))
                .ReturnsAsync(Result<bool>.Success(true));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync(Result<PTOEmployee>.Success(currentUser));

            var result = await PTORequestEndpoints.DenyPTORequest(
                _mockRequestsService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                GetEmailService(),
                request);

            AssertResultContains(result, "Forbid");
            _mockRequestsService.Verify(
                x => x.DenyRequestAsync(
                    It.IsAny<PTORequestViewModel>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()),
                Times.Never);
        }

        [TestMethod]
        public async Task AddPTORequest_WhenWorkdayIsInDifferentTimezone_ShouldCreateAllDayCalendarEvent()
        {
            SetupMockCurrentUser();

            var testDate = new DateTime(2026, 1, 15);
            var localOffset = TimeZoneInfo.Local.GetUtcOffset(testDate);
            var userTimeZone = TimeZoneInfo.GetSystemTimeZones().FirstOrDefault(x => x.GetUtcOffset(testDate) != localOffset);
            Assert.IsNotNull(userTimeZone, "Expected a timezone with a different UTC offset than the server timezone.");

            var userStart = new DateTime(2026, 1, 15, 8, 0, 0, DateTimeKind.Unspecified);
            var userEnd = new DateTime(2026, 1, 15, 17, 0, 0, DateTimeKind.Unspecified);
            var startDateUnixMs = new DateTimeOffset(userStart, userTimeZone!.GetUtcOffset(userStart)).ToUnixTimeMilliseconds();
            var endDateUnixMs = new DateTimeOffset(userEnd, userTimeZone.GetUtcOffset(userEnd)).ToUnixTimeMilliseconds();

            var requestModel = new PtoRequest
            {
                Id = 42,
                EmployeeNumber = "12345",
                FirstName = "John",
                LastName = "Doe",
                SupervisorNumber = "67890",
                RequestDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                StartDate = startDateUnixMs,
                EndDate = endDateUnixMs,
                TotalHours = 8,
                EmployeeNotes = "Test vacation",
                IsApproved = false,
                ApprovedBy = string.Empty,
                DeletedBy = string.Empty
            };

            var serializedRequest = JsonSerializer.Serialize(requestModel);
            var form = new FormCollection(
                new Dictionary<string, Microsoft.Extensions.Primitives.StringValues> { { "request", serializedRequest } },
                new FormFileCollection());
            var context = new DefaultHttpContext();
            context.Request.Form = form;

            var requestor = CreateTestPTOEmployee("12345");
            var supervisor = CreateTestPTOEmployee("67890");
            _mockRequestsService.Setup(x => x.RoundToNearestHalfHour(It.IsAny<long>())).Returns<long>(x => x);
            _mockRequestsService.Setup(x => x.GetHolidaysAsDateTimeAsync()).ReturnsAsync(Result<HashSet<DateTime>>.Success([]));
            _mockRequestsService.Setup(x => x.CalculateWorkHoursAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<HashSet<DateTime>>()))
                .ReturnsAsync(Result<float>.Success(8));
            _mockRequestsService.Setup(x => x.IsEventAllDay(It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>())).Returns(true);
            _mockRequestsService.Setup(x => x.AddRequestAsync(It.IsAny<PtoRequest>())).ReturnsAsync(Result<PtoRequest>.Success(requestModel));
            _mockRequestsService.Setup(x => x.AddEventToRequestAsync(It.IsAny<string>(), It.IsAny<int>())).ReturnsAsync(Result.Success());
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(requestModel.Id))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(CreateTestPTORequest(requestModel.Id)));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync("testuser"))
                .ReturnsAsync(Result<PTOEmployee>.Success(requestor));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync("67890"))
                .ReturnsAsync(Result<PTOEmployee>.Success(supervisor));
            _mockCalendarService.Setup(x => x.CreateEventAsync(It.IsAny<string>(), It.IsAny<CalendarEvent>()))
                .ReturnsAsync("event-id");

            await PTORequestEndpoints.AddPTORequest(
                _mockFileService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                _mockHostEnvironment.Object,
                GetEmailService(),
                context.Request);

            _mockCalendarService.Verify(
                x => x.CreateEventAsync(
                    It.IsAny<string>(),
                    It.Is<CalendarEvent>(evt => evt.IsAllDay)),
                Times.Once);
        }

        [TestMethod]
        public async Task AddPTORequest_WhenCreateOutlookEventIsFalse_ShouldNotCreateCalendarEvent()
        {
            SetupMockCurrentUser();

            var requestModel = new PtoRequest
            {
                Id = 42,
                EmployeeNumber = "12345",
                FirstName = "John",
                LastName = "Doe",
                SupervisorNumber = "67890",
                RequestDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                StartDate = DateTimeOffset.UtcNow.AddDays(5).ToUnixTimeMilliseconds(),
                EndDate = DateTimeOffset.UtcNow.AddDays(5).AddHours(8).ToUnixTimeMilliseconds(),
                TotalHours = 8,
                EmployeeNotes = "No event requested",
                IsApproved = false,
                ApprovedBy = string.Empty,
                DeletedBy = string.Empty
            };

            var serializedRequest = JsonSerializer.Serialize(requestModel);
            var form = new FormCollection(
                new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>
                {
                    { "request", serializedRequest },
                    { "createOutlookEvent", "false" }
                },
                new FormFileCollection());
            var context = new DefaultHttpContext();
            context.Request.Form = form;

            var requestor = CreateTestPTOEmployee("12345");
            var supervisor = CreateTestPTOEmployee("67890");
            _mockRequestsService.Setup(x => x.RoundToNearestHalfHour(It.IsAny<long>())).Returns<long>(x => x);
            _mockRequestsService.Setup(x => x.GetHolidaysAsDateTimeAsync()).ReturnsAsync(Result<HashSet<DateTime>>.Success([]));
            _mockRequestsService.Setup(x => x.CalculateWorkHoursAsync(It.IsAny<long>(), It.IsAny<long>(), It.IsAny<HashSet<DateTime>>()))
                .ReturnsAsync(Result<float>.Success(8));
            _mockRequestsService.Setup(x => x.AddRequestAsync(It.IsAny<PtoRequest>())).ReturnsAsync(Result<PtoRequest>.Success(requestModel));
            _mockRequestsService.Setup(x => x.GetRequestByIdAsync(requestModel.Id))
                .ReturnsAsync(Result<PTORequestViewModel>.Success(CreateTestPTORequest(requestModel.Id)));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync("testuser"))
                .ReturnsAsync(Result<PTOEmployee>.Success(requestor));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync("67890"))
                .ReturnsAsync(Result<PTOEmployee>.Success(supervisor));

            await PTORequestEndpoints.AddPTORequest(
                _mockFileService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                _mockHostEnvironment.Object,
                GetEmailService(),
                context.Request);

            _mockCalendarService.Verify(
                x => x.CreateEventAsync(
                    It.IsAny<string>(),
                    It.IsAny<CalendarEvent>()),
                Times.Never);
            _mockRequestsService.Verify(
                x => x.AddEventToRequestAsync(
                    It.IsAny<string>(),
                    It.IsAny<int>()),
                Times.Never);
        }

        [TestMethod]
        public async Task AddPTORequest_WhenStartDateIsNull_ReturnsBadRequest()
        {
            SetupMockCurrentUser();

            var form = new FormCollection(
                new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>
                {
                    { "request", """{"employeeNumber":"12345","startDate":null,"endDate":1735862400000}""" }
                },
                new FormFileCollection());
            var context = new DefaultHttpContext();
            context.Request.Form = form;

            var result = await PTORequestEndpoints.AddPTORequest(
                _mockFileService.Object,
                _mockCalendarService.Object,
                _mockEmployeesService.Object,
                _mockRequestsService.Object,
                _mockCurrentUserService.Object,
                _mockHostEnvironment.Object,
                GetEmailService(),
                context.Request);

            AssertResultContains(result, "BadRequest");
            _mockRequestsService.Verify(x => x.AddRequestAsync(It.IsAny<PtoRequest>()), Times.Never);
        }

        [TestMethod]
        public async Task UpdatePTORequest_WhenStartDateIsNull_ReturnsBadRequest()
        {
            SetupMockCurrentUser();

            var form = new FormCollection(
                new Dictionary<string, Microsoft.Extensions.Primitives.StringValues>
                {
                    { "request", """{"id":1,"employeeNumber":"12345","startDate":null,"endDate":1735862400000}""" }
                },
                new FormFileCollection());
            var context = new DefaultHttpContext();
            context.Request.Form = form;

            var result = await PTORequestEndpoints.UpdatePTORequest(
                _mockFileService.Object,
                _mockCalendarService.Object,
                _mockRequestsService.Object,
                _mockEmployeesService.Object,
                _mockCurrentUserService.Object,
                _mockHostEnvironment.Object,
                context.Request);

            AssertResultContains(result, "BadRequest");
            _mockRequestsService.Verify(x => x.GetRequestByIdAsync(It.IsAny<int>()), Times.Never);
        }

        [TestMethod]
        public async Task SendNewRequestNotification_WhenDelegateExists_IncludesRequestorSupervisorAndDelegateSupervisor()
        {
            _mockHostEnvironment.Setup(x => x.EnvironmentName).Returns("Production");

            var requestor = CreateTestPTOEmployee("12345");
            requestor.Email = "requestor@atwell.com";
            requestor.SupervisorNumber = "67890";
            var supervisor = CreateTestPTOEmployee("67890");
            supervisor.Email = "supervisor@atwell.com";
            var delegatedSupervisor = CreateTestPTOEmployee("24680");
            delegatedSupervisor.Email = "delegated.supervisor@atwell.com";

            _mockEmployeesService.Setup(x => x.GetDelegatesAsync())
                .ReturnsAsync(Result<IEnumerable<PTODelegate>>.Success(
                [
                    new PTODelegate
                    {
                        Id = 1,
                        EmployeeNumber = "12345 ",
                        SupervisorNumber = "24680",
                        CreatedBy = "test",
                        IsCalendar = false,
                        IsNotified = true
                    }
                ]));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync("24680"))
                .ReturnsAsync(Result<PTOEmployee>.Success(delegatedSupervisor));
            _mockEmployeesService.Setup(x => x.GetDirectlySupervisedEmployeesAsync("24680"))
                .ReturnsAsync(Result<IEnumerable<PTOEmployee>>.Success(
                [
                    requestor
                ]));

            var newRequest = new PtoRequest
            {
                Id = 42,
                EmployeeNumber = requestor.EmployeeNumber,
                FirstName = requestor.FirstName,
                LastName = requestor.LastName,
                SupervisorNumber = requestor.SupervisorNumber,
                RequestDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                StartDate = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeMilliseconds(),
                EndDate = DateTimeOffset.UtcNow.AddDays(2).ToUnixTimeMilliseconds(),
                TotalHours = 8,
                EmployeeNotes = "Test request",
                IsApproved = false,
                ApprovedBy = string.Empty,
                DeletedBy = string.Empty
            };

            await GetEmailService().SendNewRequestNotification("testuser", "portal-pto", newRequest, requestor, supervisor);

            _mockEmailService.Verify(x => x.SendEmailAsync(
                "testuser",
                It.IsAny<Message>(),
                It.Is<List<string>>(recipients =>
                    recipients.Count == 3 &&
                    recipients.Contains(requestor.Email) &&
                    recipients.Contains(supervisor.Email) &&
                    recipients.Contains(delegatedSupervisor.Email))),
                Times.Once);
        }

        [TestMethod]
        public async Task SendApprovedRequestNotification_WhenApproverIsDelegate_IncludesRequestorOriginalSupervisorAndDelegate()
        {
            _mockHostEnvironment.Setup(x => x.EnvironmentName).Returns("Production");

            var approvedRequest = CreateTestPTORequest(77);
            approvedRequest.EmployeeNumber = "12345";
            approvedRequest.SupervisorNumber = "67890";
            approvedRequest.ApprovedDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            var requestor = CreateTestPTOEmployee("12345");
            requestor.Email = "requestor@atwell.com";
            requestor.SupervisorNumber = "67890";
            var supervisor = CreateTestPTOEmployee("67890");
            supervisor.Email = "supervisor@atwell.com";
            var delegatedSupervisor = CreateTestPTOEmployee("24680");
            delegatedSupervisor.Email = "delegated.supervisor@atwell.com";

            _mockEmployeesService.Setup(x => x.GetDelegatesAsync())
                .ReturnsAsync(Result<IEnumerable<PTODelegate>>.Success(
                [
                    new PTODelegate
                    {
                        Id = 1,
                        EmployeeNumber = "12345",
                        SupervisorNumber = "24680",
                        CreatedBy = "test",
                        IsCalendar = false,
                        IsNotified = true
                    }
                ]));
            _mockEmployeesService.Setup(x => x.GetEmployeeByIdOrUsernameAsync(It.IsAny<string>()))
                .ReturnsAsync((string id) =>
                {
                    return id switch
                    {
                        "12345" => Result<PTOEmployee>.Success(requestor),
                        "67890" => Result<PTOEmployee>.Success(supervisor),
                        "24680" => Result<PTOEmployee>.Success(delegatedSupervisor),
                        _ => Result<PTOEmployee>.Failure(Error.NotFound("Employee", id))
                    };
                });
            _mockEmployeesService.Setup(x => x.GetDirectlySupervisedEmployeesAsync("24680"))
                .ReturnsAsync(Result<IEnumerable<PTOEmployee>>.Success(
                [
                    requestor
                ]));

            await GetEmailService().SendApprovedRequestNotification("testuser", "portal-pto", approvedRequest, delegatedSupervisor);

            _mockEmailService.Verify(x => x.SendEmailAsync(
                "testuser",
                It.IsAny<Message>(),
                It.Is<List<string>>(recipients =>
                    recipients.Count == 3 &&
                    recipients.Contains(requestor.Email) &&
                    recipients.Contains(supervisor.Email) &&
                    recipients.Contains(delegatedSupervisor.Email))),
                Times.Once);
        }

        [TestMethod]
        public async Task SendNewRequestNotification_WhenDelegateIsNotNotified_ExcludesDelegateSupervisor()
        {
            _mockHostEnvironment.Setup(x => x.EnvironmentName).Returns("Production");

            var requestor = CreateTestPTOEmployee("12345");
            requestor.Email = "requestor@atwell.com";
            requestor.SupervisorNumber = "67890";
            var supervisor = CreateTestPTOEmployee("67890");
            supervisor.Email = "supervisor@atwell.com";

            _mockEmployeesService.Setup(x => x.GetDelegatesAsync())
                .ReturnsAsync(Result<IEnumerable<PTODelegate>>.Success(
                [
                    new PTODelegate
                    {
                        Id = 1,
                        EmployeeNumber = "12345",
                        SupervisorNumber = "24680",
                        CreatedBy = "test",
                        IsCalendar = false,
                        IsNotified = false
                    }
                ]));

            var newRequest = new PtoRequest
            {
                Id = 78,
                EmployeeNumber = requestor.EmployeeNumber,
                FirstName = requestor.FirstName,
                LastName = requestor.LastName,
                SupervisorNumber = requestor.SupervisorNumber,
                RequestDate = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                StartDate = DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeMilliseconds(),
                EndDate = DateTimeOffset.UtcNow.AddDays(2).ToUnixTimeMilliseconds(),
                TotalHours = 8,
                EmployeeNotes = "Test request",
                IsApproved = false,
                ApprovedBy = string.Empty,
                DeletedBy = string.Empty
            };

            await GetEmailService().SendNewRequestNotification("testuser", "portal-pto", newRequest, requestor, supervisor);

            _mockEmailService.Verify(x => x.SendEmailAsync(
                "testuser",
                It.IsAny<Message>(),
                It.Is<List<string>>(recipients =>
                    recipients.Count == 2 &&
                    recipients.Contains(requestor.Email) &&
                    recipients.Contains(supervisor.Email))),
                Times.Once);
            _mockEmployeesService.Verify(x => x.GetEmployeeByIdOrUsernameAsync("24680"), Times.Never);
        }

        private EmailService GetEmailService()
        {
            return new EmailService(
                _mockEmailService.Object,
                _mockEmployeesService.Object,
                _mockRequestsService.Object,
                _mockFileService.Object,
                _mockGraphServiceClientWrapper.Object,
                _mockLoggingService.Object,
                _mockHostEnvironment.Object,
                _mockConfiguration.Object
            );
        }
    }
}
