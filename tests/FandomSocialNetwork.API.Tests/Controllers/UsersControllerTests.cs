using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FandomSocialNetwork.API.Controllers;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Controllers;

public class UsersControllerTests : ControllerTestBase
{
    private readonly UsersController _controller;
    private readonly Mock<IUserService> _userServiceMock;

    public UsersControllerTests()
    {
        _userServiceMock = new Mock<IUserService>();
        _controller = new UsersController(_userServiceMock.Object);
    }

    [Fact]
    public async Task GetById_WithValidId_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var user = new ApplicationUser
        {
            Id = userId,
            Email = "test@example.com",
            DisplayName = "Test User",
            IsActive = true
        };

        _userServiceMock.Setup(s => s.GetByIdAsync(userId))
            .ReturnsAsync(user);

        // Act
        var result = await _controller.GetById(userId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(user);
    }

    [Fact]
    public async Task GetById_WithInactiveUser_ReturnsNotFound()
    {
        // Arrange
        var userId = "user-id";
        var user = new ApplicationUser
        {
            Id = userId,
            Email = "test@example.com",
            DisplayName = "Test User",
            IsActive = false
        };

        _userServiceMock.Setup(s => s.GetByIdAsync(userId))
            .ReturnsAsync(user);

        // Act
        var result = await _controller.GetById(userId);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetById_WithNonExistentUser_ReturnsNotFound()
    {
        // Arrange
        var userId = "non-existent-id";

        _userServiceMock.Setup(s => s.GetByIdAsync(userId))
            .ReturnsAsync((ApplicationUser?)null);

        // Act
        var result = await _controller.GetById(userId);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetByUsername_WithValidUsername_ReturnsOk()
    {
        // Arrange
        var username = "testuser";
        var user = new ApplicationUser
        {
            Id = "user-id",
            UserName = username,
            Email = "test@example.com",
            DisplayName = "Test User",
            IsActive = true
        };

        _userServiceMock.Setup(s => s.GetByUsernameAsync(username))
            .ReturnsAsync(user);

        // Act
        var result = await _controller.GetByUsername(username);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(user);
    }

    [Fact]
    public async Task GetCurrentUser_WithAuthorizedUser_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var user = new ApplicationUser
        {
            Id = userId,
            Email = "test@example.com",
            DisplayName = "Test User",
            Bio = "Test Bio",
            AvatarUrl = "avatar.jpg",
            CoverImageUrl = "cover.jpg",
            CreatedAt = DateTime.UtcNow,
            LastActiveAt = DateTime.UtcNow
        };

        SetupAuthorizedUser(_controller, userId);
        _userServiceMock.Setup(s => s.GetByIdAsync(userId))
            .ReturnsAsync(user);

        // Act
        var result = await _controller.GetCurrentUser();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task GetCurrentUser_WithoutUserId_ReturnsUnauthorized()
    {
        // Arrange
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new Microsoft.AspNetCore.Http.DefaultHttpContext
            {
                User = new System.Security.Claims.ClaimsPrincipal()
            }
        };

        // Act
        var result = await _controller.GetCurrentUser();

        // Assert
        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task Search_ReturnsOk()
    {
        // Arrange
        var query = "test";
        var users = new List<ApplicationUser>
        {
            new ApplicationUser { Id = "1", DisplayName = "Test User 1" },
            new ApplicationUser { Id = "2", DisplayName = "Test User 2" }
        };

        _userServiceMock.Setup(s => s.SearchAsync(query, 1, 20))
            .ReturnsAsync(users);

        // Act
        var result = await _controller.Search(query);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(users);
    }

    [Fact]
    public async Task Follow_WithValidData_ReturnsOk()
    {
        // Arrange
        var followerId = "follower-id";
        var followeeId = "followee-id";

        SetupAuthorizedUser(_controller, followerId);
        _userServiceMock.Setup(s => s.FollowUserAsync(followerId, followeeId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Follow(followeeId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Successfully followed user");
        _userServiceMock.Verify(s => s.FollowUserAsync(followerId, followeeId), Times.Once);
    }

    [Fact]
    public async Task Follow_WithFailedOperation_ReturnsBadRequest()
    {
        // Arrange
        var followerId = "follower-id";
        var followeeId = "followee-id";

        SetupAuthorizedUser(_controller, followerId);
        _userServiceMock.Setup(s => s.FollowUserAsync(followerId, followeeId))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.Follow(followeeId);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.Value.Should().Be("Failed to follow user");
    }

    [Fact]
    public async Task Unfollow_WithValidData_ReturnsOk()
    {
        // Arrange
        var followerId = "follower-id";
        var followeeId = "followee-id";

        SetupAuthorizedUser(_controller, followerId);
        _userServiceMock.Setup(s => s.UnfollowUserAsync(followerId, followeeId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Unfollow(followeeId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Successfully unfollowed user");
    }

    [Fact]
    public async Task GetFollowing_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var following = new List<ApplicationUser>
        {
            new ApplicationUser { Id = "1", DisplayName = "User 1" },
            new ApplicationUser { Id = "2", DisplayName = "User 2" }
        };

        _userServiceMock.Setup(s => s.GetFollowingAsync(userId, 1, 20))
            .ReturnsAsync(following);

        // Act
        var result = await _controller.GetFollowing(userId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(following);
    }

    [Fact]
    public async Task GetFollowers_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var followers = new List<ApplicationUser>
        {
            new ApplicationUser { Id = "1", DisplayName = "Follower 1" },
            new ApplicationUser { Id = "2", DisplayName = "Follower 2" }
        };

        _userServiceMock.Setup(s => s.GetFollowersAsync(userId, 1, 20))
            .ReturnsAsync(followers);

        // Act
        var result = await _controller.GetFollowers(userId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(followers);
    }

    [Fact]
    public async Task GetStatistics_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var statistics = new UserStatistics
        {
            PostsCount = 10,
            CommentsCount = 20,
            LikesReceivedCount = 30,
            FollowersCount = 5,
            FollowingCount = 8
        };

        _userServiceMock.Setup(s => s.GetUserStatisticsAsync(userId))
            .ReturnsAsync(statistics);

        // Act
        var result = await _controller.GetStatistics(userId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(statistics);
    }

    [Fact]
    public async Task IsFollowing_WithAuthorizedUser_ReturnsOk()
    {
        // Arrange
        var followerId = "follower-id";
        var followeeId = "followee-id";

        SetupAuthorizedUser(_controller, followerId);
        _userServiceMock.Setup(s => s.IsFollowingAsync(followerId, followeeId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.IsFollowing(followeeId);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        var value = okResult!.Value;
        value.Should().NotBeNull();
    }
}

