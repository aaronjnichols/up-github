using Microsoft.Extensions.Caching.Memory;
using Microsoft.Graph.Models;
using Microsoft.Graph.Users.Item.CheckMemberGroups;
using Moq;
using UnifiedPlatform.Common.Services;

namespace UnifiedPlatform.Test;

[TestClass]
public class UserServiceTests
{
    private Mock<IConfigurationService> _configurationServiceMock = null!;
    private Mock<IGraphServiceClientWrapper> _graphClientWrapperMock = null!;
    private Mock<IFileService> _fileServiceMock = null!;
    private MemoryCache _memoryCache = null!;

    [TestInitialize]
    public void Setup()
    {
        _configurationServiceMock = new Mock<IConfigurationService>();
        _graphClientWrapperMock = new Mock<IGraphServiceClientWrapper>();
        _fileServiceMock = new Mock<IFileService>();
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
    }

    [TestMethod]
    public async Task GetUserIdAsync_WithNullUsername_ThrowsArgumentException()
    {
        var userService = GetUserService();

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await userService.GetUserIdAsync(null!);
        });
    }

    [TestMethod]
    public async Task GetUserIdAsync_WithValidUsername_ReturnsUserId()
    {
        var userService = GetUserService();
        var username = "testuser";
        var userId = "user-123";

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        var result = await userService.GetUserIdAsync(username);

        Assert.IsNotNull(result);
        Assert.AreEqual(userId, result);
    }

    [TestMethod]
    public async Task GetUserIdAsync_WithNonExistentUsername_ReturnsNull()
    {
        var userService = GetUserService();
        var username = "nonexistent";

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse { Value = new List<User>() });

        var result = await userService.GetUserIdAsync(username);

        Assert.IsNull(result);
    }

    [TestMethod]
    public async Task GetUserIdAsync_CachesResult()
    {
        var userService = GetUserService();
        var username = "testuser";
        var userId = "user-123";

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        var result1 = await userService.GetUserIdAsync(username);
        var result2 = await userService.GetUserIdAsync(username);

        Assert.AreEqual(result1, result2);
        _graphClientWrapperMock.Verify(x => x.GetUsersAsync(It.IsAny<string>()), Times.Once);
    }

    [TestMethod]
    public async Task IsUserInGroupAsync_WithNullUsername_ThrowsException()
    {
        var userService = GetUserService();
        var groupId = Guid.NewGuid();

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await userService.IsUserInGroupAsync(null!, groupId);
        });
    }

    [TestMethod]
    public async Task IsUserInGroupAsync_WithValidParameters_ReturnsTrueIfUserInGroup()
    {
        var userService = GetUserService();
        var username = "testuser";
        var userId = "user-123";
        var groupId = Guid.NewGuid();

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        _graphClientWrapperMock
            .Setup(x => x.CheckMemberGroupsAsync(userId, It.IsAny<CheckMemberGroupsPostRequestBody>()))
            .ReturnsAsync(new CheckMemberGroupsPostResponse
            {
                Value = new List<string> { groupId.ToString() }
            });

        var result = await userService.IsUserInGroupAsync(username, groupId);

        Assert.IsTrue(result);
    }

    [TestMethod]
    public async Task IsUserInGroupAsync_WithValidParameters_ReturnsFalseIfUserNotInGroup()
    {
        var userService = GetUserService();
        var username = "testuser";
        var userId = "user-123";
        var groupId = Guid.NewGuid();

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        _graphClientWrapperMock
            .Setup(x => x.CheckMemberGroupsAsync(userId, It.IsAny<CheckMemberGroupsPostRequestBody>()))
            .ReturnsAsync(new CheckMemberGroupsPostResponse
            {
                Value = new List<string>()
            });

        var result = await userService.IsUserInGroupAsync(username, groupId);

        Assert.IsFalse(result);
    }

    [TestMethod]
    public async Task GetUserGroupMembershipsAsync_WithNullUsername_ThrowsException()
    {
        var userService = GetUserService();

        await Assert.ThrowsAsync<ArgumentException>(async () =>
        {
            await userService.GetUserGroupMembershipsAsync(null!);
        });
    }

    [TestMethod]
    public async Task GetUserGroupMembershipsAsync_WithValidUsername_ReturnsGroupIds()
    {
        var userService = GetUserService();
        var username = "testuser";
        var userId = "user-123";
        var groupId1 = Guid.NewGuid();
        var groupId2 = Guid.NewGuid();

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        _graphClientWrapperMock
            .Setup(x => x.GetUserMemberOfAsync(userId))
            .ReturnsAsync(new DirectoryObjectCollectionResponse
            {
                Value = new List<DirectoryObject>
                {
                    new DirectoryObject { Id = groupId1.ToString() },
                    new DirectoryObject { Id = groupId2.ToString() }
                }
            });

        var result = await userService.GetUserGroupMembershipsAsync(username);

        Assert.IsNotNull(result);
        Assert.HasCount(2, result);
        Assert.Contains(groupId1, result);
        Assert.Contains(groupId2, result);
    }

    [TestMethod]
    public async Task GetUserGroupMembershipsAsync_CachesResult()
    {
        var userService = GetUserService();
        var username = "testuser";
        var userId = "user-123";
        var groupId = Guid.NewGuid();

        _graphClientWrapperMock
            .Setup(x => x.GetUsersAsync(It.IsAny<string>()))
            .ReturnsAsync(new UserCollectionResponse
            {
                Value = new List<User> { new User { Id = userId } }
            });

        _graphClientWrapperMock
            .Setup(x => x.GetUserMemberOfAsync(userId))
            .ReturnsAsync(new DirectoryObjectCollectionResponse
            {
                Value = new List<DirectoryObject>
                {
                    new DirectoryObject { Id = groupId.ToString() }
                }
            });

        var result1 = await userService.GetUserGroupMembershipsAsync(username);
        var result2 = await userService.GetUserGroupMembershipsAsync(username);

        Assert.HasCount(result1.Count, result2);
        _graphClientWrapperMock.Verify(x => x.GetUserMemberOfAsync(userId), Times.Once);
    }

    private IUserService GetUserService()
    {
        return new GraphService(_configurationServiceMock.Object, _memoryCache, _fileServiceMock.Object, _graphClientWrapperMock.Object);
    }
}
