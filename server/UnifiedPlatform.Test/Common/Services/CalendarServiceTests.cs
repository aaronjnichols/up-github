using Microsoft.Extensions.Caching.Memory;
using Microsoft.Graph.Models;
using Moq;
using UnifiedPlatform.Common.Models;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test;

[TestClass]
public class CalendarServiceTests
{
    private Mock<IConfigurationService> _configurationServiceMock = null!;
    private Mock<IGraphServiceClientWrapper> _graphServiceClientWrapperMock = null!;
    private Mock<IFileService> _fileServiceMock = null!;
    private MemoryCache _memoryCache = null!;

    [TestInitialize]
    public void Setup()
    {
        _configurationServiceMock = new Mock<IConfigurationService>();
        _configurationServiceMock.Setup(x => x.MicrosoftGraphAppId)
            .Returns("9879839d-e65a-4745-b98b-cd68b7165f24");
        _configurationServiceMock.Setup(x => x.MicrosoftGraphTenantId)
            .Returns("e30a316f-6658-4c4d-8940-2255dcac397f");
        _configurationServiceMock.Setup(x => x.MicrosoftGraphClientSecret)
            .Returns("-3LI8gZUJR2GA9T.wO~8Es599A1HjdR~~c");

        _graphServiceClientWrapperMock = new Mock<IGraphServiceClientWrapper>();
        _fileServiceMock = new Mock<IFileService>();
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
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

        _graphServiceClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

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

        _graphServiceClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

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

        _graphServiceClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        _graphServiceClientWrapperMock
            .Setup(x => x.UpdateEventAsync(userId, eventId, It.IsAny<Event>()))
            .Returns(Task.CompletedTask);

        var calendarService = GetService();
        await calendarService.UpdateEventAsync(username, eventId, updatedEvent);

        _graphServiceClientWrapperMock.Verify(x => x.UpdateEventAsync(userId, eventId, It.IsAny<Event>()), Times.Once);
    }

    private GraphService GetService()
    {
        return new GraphService(_configurationServiceMock.Object, _memoryCache, _fileServiceMock.Object, _graphServiceClientWrapperMock.Object);
    }
}
