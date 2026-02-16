using Microsoft.Extensions.Logging;
using Microsoft.Graph.Models;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test;

[TestClass]
public class CalendarServiceTests
{
    private Mock<IUserService> _userServiceMock = null!;
    private Mock<IGraphServiceClientWrapper> _graphServiceClientWrapperMock = null!;
    private Mock<ILogger<GraphCalendarService>> _loggerMock = null!;

    [TestInitialize]
    public void Setup()
    {
        _userServiceMock = new Mock<IUserService>();
        _graphServiceClientWrapperMock = new Mock<IGraphServiceClientWrapper>();
        _loggerMock = new Mock<ILogger<GraphCalendarService>>();
    }

    [TestMethod]
    public async Task GetCalendarEventsAsync_WithNullUsername_ThrowsException()
    {
        var calendarService = GetService();

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await calendarService.GetCalendarEventsAsync(null!, default, default);
        });
    }

    [TestMethod]
    public async Task GetCalendarEventsAsync_WithValidUsername_ReturnsCalendarEvents()
    {
        var username = "testuser";
        var userId = "user-123";
        var start = DateTime.UtcNow.AddDays(-7);
        var end = DateTime.UtcNow.AddDays(7);

        _userServiceMock
            .Setup(x => x.GetUserIdAsync(username))
            .ReturnsAsync(userId);

        _graphServiceClientWrapperMock
            .Setup(x => x.GetCalendarViewAsync(userId, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync(new EventCollectionResponse
            {
                Value = new List<Event>
                {
                    new Event
                    {
                        Id = "event-1",
                        Subject = "Team Meeting",
                        Start = new DateTimeTimeZone
                        {
                            DateTime = start.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                            TimeZone = "UTC"
                        },
                        End = new DateTimeTimeZone
                        {
                            DateTime = end.ToString("yyyy-MM-ddTHH:mm:ss.fff"),
                            TimeZone = "UTC"
                        }
                    }
                }
            });

        var calendarService = GetService();
        var result = await calendarService.GetCalendarEventsAsync(username, start, end);

        Assert.IsNotNull(result);
        Assert.AreEqual(1, result.Count());
        Assert.AreEqual("Team Meeting", result.First().Title);
    }

    [TestMethod]
    public async Task CreateEventAsync_WithNullUsername_ThrowsException()
    {
        var calendarService = GetService();
        var calendarEvent = new CalendarEvent
        {
            Title = "Test Event",
            StartDate = DateTimeOffset.UtcNow.AddDays(1),
            EndDate = DateTimeOffset.UtcNow.AddDays(1).AddHours(1)
        };

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await calendarService.CreateEventAsync(null!, calendarEvent);
        });
    }

    [TestMethod]
    public async Task CreateEventAsync_WithValidEvent_ReturnsEventId()
    {
        var username = "testuser";
        var userId = "user-123";
        var eventId = "event-123";
        var calendarEvent = new CalendarEvent
        {
            Title = "Team Meeting",
            StartDate = DateTimeOffset.UtcNow.AddDays(1),
            EndDate = DateTimeOffset.UtcNow.AddDays(1).AddHours(1),
            Location = "Conference Room A",
            Description = "Quarterly team sync"
        };

        _userServiceMock
            .Setup(x => x.GetUserIdAsync(username))
            .ReturnsAsync(userId);

        _graphServiceClientWrapperMock
            .Setup(x => x.CreateEventAsync(userId, It.IsAny<Event>()))
            .ReturnsAsync(new Event { Id = eventId });

        var calendarService = GetService();
        var result = await calendarService.CreateEventAsync(username, calendarEvent);

        Assert.IsNotNull(result);
        Assert.AreEqual(eventId, result);
        _graphServiceClientWrapperMock.Verify(x => x.CreateEventAsync(userId, It.IsAny<Event>()), Times.Once);
    }

    [TestMethod]
    public async Task UpdateEventAsync_WithNullUsername_ThrowsException()
    {
        var calendarService = GetService();
        var calendarEvent = new CalendarEvent
        {
            Title = "Updated Event",
            StartDate = DateTimeOffset.UtcNow.AddDays(2),
            EndDate = DateTimeOffset.UtcNow.AddDays(2).AddHours(1)
        };

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await calendarService.UpdateEventAsync(null!, "event-id", calendarEvent);
        });
    }

    [TestMethod]
    public async Task UpdateEventAsync_WithValidParameters_CompletesSuccessfully()
    {
        var username = "testuser";
        var userId = "user-123";
        var eventId = "event-456";
        var updatedEvent = new CalendarEvent
        {
            Title = "Updated Meeting",
            StartDate = DateTimeOffset.UtcNow.AddDays(2),
            EndDate = DateTimeOffset.UtcNow.AddDays(2).AddHours(2),
            Description = "Updated description"
        };

        _userServiceMock
            .Setup(x => x.GetUserIdAsync(username))
            .ReturnsAsync(userId);

        _graphServiceClientWrapperMock
            .Setup(x => x.UpdateEventAsync(userId, eventId, It.IsAny<Event>()))
            .Returns(Task.CompletedTask);

        var calendarService = GetService();
        await calendarService.UpdateEventAsync(username, eventId, updatedEvent);

        _graphServiceClientWrapperMock.Verify(x => x.UpdateEventAsync(userId, eventId, It.IsAny<Event>()), Times.Once);
    }

    private GraphCalendarService GetService()
    {
        return new GraphCalendarService(_userServiceMock.Object, _graphServiceClientWrapperMock.Object, _loggerMock.Object);
    }
}
