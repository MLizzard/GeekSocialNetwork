using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Moq;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Tests.Helpers;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Services;

public class UserServiceTests : TestBase
{
    private readonly UserService _userService;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<IFileUploadService> _fileUploadServiceMock;

    public UserServiceTests()
    {
        // Setup UserManager to work with InMemory database
        UserManagerMock.Setup(um => um.FindByIdAsync(It.IsAny<string>()))
            .Returns<string>(id =>
            {
                var user = Context.Users.Find(id);
                return Task.FromResult(user);
            });

        UserManagerMock.Setup(um => um.FindByNameAsync(It.IsAny<string>()))
            .Returns<string>(username =>
            {
                var user = Context.Users.FirstOrDefault(u => u.UserName == username);
                return Task.FromResult(user);
            });

        UserManagerMock.Setup(um => um.Users)
            .Returns(Context.Users);

        UserManagerMock.Setup(um => um.UpdateAsync(It.IsAny<ApplicationUser>()))
            .Returns<ApplicationUser>(user =>
            {
                Context.Users.Update(user);
                Context.SaveChanges();
                return Task.FromResult(IdentityResult.Success);
            });

        _notificationServiceMock = new Mock<INotificationService>();
        _fileUploadServiceMock = new Mock<IFileUploadService>();

        _userService = new UserService(
            Context,
            UserManagerMock.Object,
            _notificationServiceMock.Object,
            _fileUploadServiceMock.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsUser()
    {
        // Arrange
        var user = await CreateTestUserAsync("test@example.com", "Test User");

        // Act
        var result = await _userService.GetByIdAsync(user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.Email.Should().Be(user.Email);
        result.DisplayName.Should().Be(user.DisplayName);
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        // Arrange
        var invalidId = Guid.NewGuid().ToString();

        // Act
        var result = await _userService.GetByIdAsync(invalidId);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByUsernameAsync_WithValidUsername_ReturnsUser()
    {
        // Arrange
        var user = await CreateTestUserAsync("test@example.com", "Test User");

        // Act
        var result = await _userService.GetByUsernameAsync(user.UserName!);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(user.Id);
        result.UserName.Should().Be(user.UserName);
    }

    [Fact]
    public async Task GetByUsernameAsync_WithInvalidUsername_ReturnsNull()
    {
        // Arrange
        var invalidUsername = "nonexistent";

        // Act
        var result = await _userService.GetByUsernameAsync(invalidUsername);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task SearchAsync_WithMatchingQuery_ReturnsUsers()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("john@example.com", "John Doe");
        var user2 = await CreateTestUserAsync("jane@example.com", "Jane Smith");
        var user3 = await CreateTestUserAsync("bob@example.com", "Bob Williams");

        // Act
        var result = await _userService.SearchAsync("John");

        // Assert
        result.Should().NotBeEmpty();
        result.Should().Contain(u => u.Id == user1.Id);
        result.Should().NotContain(u => u.Id == user2.Id);
        result.Should().NotContain(u => u.Id == user3.Id);
    }

    [Fact]
    public async Task SearchAsync_WithPagination_ReturnsCorrectPage()
    {
        // Arrange
        for (int i = 1; i <= 25; i++)
        {
            await CreateTestUserAsync($"user{i}@example.com", $"User {i}");
        }

        // Act
        var page1 = await _userService.SearchAsync("User", page: 1, pageSize: 10);
        var page2 = await _userService.SearchAsync("User", page: 2, pageSize: 10);

        // Assert
        page1.Should().HaveCount(10);
        page2.Should().HaveCount(10);
        page1.Should().NotIntersectWith(page2);
    }

    [Fact]
    public async Task UpdateProfileAsync_WithValidRequest_UpdatesUser()
    {
        // Arrange
        var user = await CreateTestUserAsync("test@example.com", "Old Name");
        var request = new UpdateProfileRequest
        {
            DisplayName = "New Name",
            Bio = "New Bio",
            AvatarUrl = "https://example.com/avatar.jpg",
            CoverImageUrl = "https://example.com/cover.jpg"
        };

        // Act
        var result = await _userService.UpdateProfileAsync(user.Id, request);

        // Assert
        result.Should().NotBeNull();
        result!.DisplayName.Should().Be("New Name");
        result.Bio.Should().Be("New Bio");
        result.AvatarUrl.Should().Be("https://example.com/avatar.jpg");
        result.CoverImageUrl.Should().Be("https://example.com/cover.jpg");

        // Verify changes persisted
        var updatedUser = Context.Users.Find(user.Id);
        updatedUser!.DisplayName.Should().Be("New Name");
        updatedUser.Bio.Should().Be("New Bio");
    }

    [Fact]
    public async Task UpdateProfileAsync_WithInvalidUserId_ReturnsNull()
    {
        // Arrange
        var invalidId = Guid.NewGuid().ToString();
        var request = new UpdateProfileRequest { DisplayName = "New Name" };

        // Act
        var result = await _userService.UpdateProfileAsync(invalidId, request);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateProfileAsync_WithFormRequest_UploadsFiles()
    {
        // Arrange
        var user = await CreateTestUserAsync("test@example.com", "Test User");
        var avatarFile = new Mock<IFormFile>();
        avatarFile.Setup(f => f.FileName).Returns("avatar.jpg");
        avatarFile.Setup(f => f.Length).Returns(1024);

        var coverFile = new Mock<IFormFile>();
        coverFile.Setup(f => f.FileName).Returns("cover.jpg");
        coverFile.Setup(f => f.Length).Returns(2048);

        _fileUploadServiceMock.Setup(s => s.UploadImageAsync(It.IsAny<IFormFile>()))
            .Returns<IFormFile>(file =>
            {
                var result = new FileUploadResult
                {
                    Success = true,
                    FileUrl = $"https://example.com/{file.FileName}",
                    FileName = file.FileName,
                    FileSize = file.Length
                };
                return Task.FromResult(result);
            });

        _fileUploadServiceMock.Setup(s => s.DeleteFileAsync(It.IsAny<string>()))
            .Returns<string>(path => Task.FromResult(true));

        var request = new UpdateProfileFormRequest
        {
            DisplayName = "Updated Name",
            Bio = "Updated Bio",
            AvatarFile = avatarFile.Object,
            CoverImageFile = coverFile.Object
        };

        // Act
        var result = await _userService.UpdateProfileAsync(user.Id, request);

        // Assert
        result.Should().NotBeNull();
        result!.DisplayName.Should().Be("Updated Name");
        result.Bio.Should().Be("Updated Bio");
        result.AvatarUrl.Should().Be("https://example.com/avatar.jpg");
        result.CoverImageUrl.Should().Be("https://example.com/cover.jpg");

        _fileUploadServiceMock.Verify(s => s.UploadImageAsync(avatarFile.Object), Times.Once);
        _fileUploadServiceMock.Verify(s => s.UploadImageAsync(coverFile.Object), Times.Once);
    }

    [Fact]
    public async Task FollowUserAsync_WithValidUsers_CreatesFollow()
    {
        // Arrange
        var follower = await CreateTestUserAsync("follower@example.com", "Follower");
        var followed = await CreateTestUserAsync("followed@example.com", "Followed");

        _notificationServiceMock.Setup(s => s.CreateAsync(It.IsAny<CreateNotificationRequest>()))
            .Returns<CreateNotificationRequest>(req =>
            {
                var notification = new Notification
                {
                    Id = 1,
                    UserId = req.UserId,
                    Title = req.Title,
                    Message = req.Message,
                    Type = req.Type,
                    CreatedAt = DateTime.UtcNow
                };
                return Task.FromResult(notification);
            });

        // Act
        var result = await _userService.FollowUserAsync(follower.Id, followed.Id);

        // Assert
        result.Should().BeTrue();
        var follow = Context.Follows.FirstOrDefault(f => f.FollowerId == follower.Id && f.FollowedId == followed.Id);
        follow.Should().NotBeNull();

        _notificationServiceMock.Verify(s => s.CreateAsync(It.Is<CreateNotificationRequest>(
            req => req.UserId == followed.Id && req.Type == NotificationType.NewFollower)), Times.Once);
    }

    [Fact]
    public async Task FollowUserAsync_WithSameUser_ReturnsFalse()
    {
        // Arrange
        var user = await CreateTestUserAsync("test@example.com", "Test User");

        // Act
        var result = await _userService.FollowUserAsync(user.Id, user.Id);

        // Assert
        result.Should().BeFalse();
        Context.Follows.Should().BeEmpty();
    }

    [Fact]
    public async Task FollowUserAsync_WhenAlreadyFollowing_ReturnsFalse()
    {
        // Arrange
        var follower = await CreateTestUserAsync("follower@example.com", "Follower");
        var followed = await CreateTestUserAsync("followed@example.com", "Followed");

        var existingFollow = new Follow
        {
            FollowerId = follower.Id,
            FollowedId = followed.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Follows.Add(existingFollow);
        await Context.SaveChangesAsync();

        // Act
        var result = await _userService.FollowUserAsync(follower.Id, followed.Id);

        // Assert
        result.Should().BeFalse();
        Context.Follows.Should().HaveCount(1);
    }

    [Fact]
    public async Task UnfollowUserAsync_WithExistingFollow_RemovesFollow()
    {
        // Arrange
        var follower = await CreateTestUserAsync("follower@example.com", "Follower");
        var followed = await CreateTestUserAsync("followed@example.com", "Followed");

        var follow = new Follow
        {
            FollowerId = follower.Id,
            FollowedId = followed.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Follows.Add(follow);
        await Context.SaveChangesAsync();

        // Act
        var result = await _userService.UnfollowUserAsync(follower.Id, followed.Id);

        // Assert
        result.Should().BeTrue();
        Context.Follows.Should().BeEmpty();
    }

    [Fact]
    public async Task UnfollowUserAsync_WithNonExistentFollow_ReturnsFalse()
    {
        // Arrange
        var follower = await CreateTestUserAsync("follower@example.com", "Follower");
        var followed = await CreateTestUserAsync("followed@example.com", "Followed");

        // Act
        var result = await _userService.UnfollowUserAsync(follower.Id, followed.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsFollowingAsync_WhenFollowing_ReturnsTrue()
    {
        // Arrange
        var follower = await CreateTestUserAsync("follower@example.com", "Follower");
        var followed = await CreateTestUserAsync("followed@example.com", "Followed");

        var follow = new Follow
        {
            FollowerId = follower.Id,
            FollowedId = followed.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Follows.Add(follow);
        await Context.SaveChangesAsync();

        // Act
        var result = await _userService.IsFollowingAsync(follower.Id, followed.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsFollowingAsync_WhenNotFollowing_ReturnsFalse()
    {
        // Arrange
        var follower = await CreateTestUserAsync("follower@example.com", "Follower");
        var followed = await CreateTestUserAsync("followed@example.com", "Followed");

        // Act
        var result = await _userService.IsFollowingAsync(follower.Id, followed.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetFollowingAsync_ReturnsFollowingUsers()
    {
        // Arrange
        var user = await CreateTestUserAsync("user@example.com", "User");
        var followed1 = await CreateTestUserAsync("followed1@example.com", "Followed 1");
        var followed2 = await CreateTestUserAsync("followed2@example.com", "Followed 2");

        var follow1 = new Follow
        {
            FollowerId = user.Id,
            FollowedId = followed1.Id,
            CreatedAt = DateTime.UtcNow
        };
        var follow2 = new Follow
        {
            FollowerId = user.Id,
            FollowedId = followed2.Id,
            CreatedAt = DateTime.UtcNow.AddMinutes(1)
        };
        Context.Follows.AddRange(follow1, follow2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _userService.GetFollowingAsync(user.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(u => u.Id == followed1.Id);
        result.Should().Contain(u => u.Id == followed2.Id);
    }

    [Fact]
    public async Task GetFollowersAsync_ReturnsFollowers()
    {
        // Arrange
        var user = await CreateTestUserAsync("user@example.com", "User");
        var follower1 = await CreateTestUserAsync("follower1@example.com", "Follower 1");
        var follower2 = await CreateTestUserAsync("follower2@example.com", "Follower 2");

        var follow1 = new Follow
        {
            FollowerId = follower1.Id,
            FollowedId = user.Id,
            CreatedAt = DateTime.UtcNow
        };
        var follow2 = new Follow
        {
            FollowerId = follower2.Id,
            FollowedId = user.Id,
            CreatedAt = DateTime.UtcNow.AddMinutes(1)
        };
        Context.Follows.AddRange(follow1, follow2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _userService.GetFollowersAsync(user.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(u => u.Id == follower1.Id);
        result.Should().Contain(u => u.Id == follower2.Id);
    }

    [Fact]
    public async Task GetUserStatisticsAsync_ReturnsCorrectStatistics()
    {
        // Arrange
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(user.Id, "Test Community");

        // Create posts
        var post1 = new Post
        {
            Title = "Post 1",
            Content = "Content 1",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var post2 = new Post
        {
            Title = "Post 2",
            Content = "Content 2",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.AddRange(post1, post2);
        await Context.SaveChangesAsync();

        // Create comments
        var comment = new Comment
        {
            Content = "Comment",
            AuthorId = user.Id,
            PostId = post1.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Create likes on posts
        var likeUser = await CreateTestUserAsync("liker@example.com", "Liker");
        var like = new Like
        {
            UserId = likeUser.Id,
            PostId = post1.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Likes.Add(like);
        await Context.SaveChangesAsync();

        // Create follows
        var follower = await CreateTestUserAsync("follower@example.com", "Follower");
        var follow = new Follow
        {
            FollowerId = follower.Id,
            FollowedId = user.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Follows.Add(follow);
        await Context.SaveChangesAsync();

        // Create following
        var followed = await CreateTestUserAsync("followed@example.com", "Followed");
        var following = new Follow
        {
            FollowerId = user.Id,
            FollowedId = followed.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Follows.Add(following);
        await Context.SaveChangesAsync();

        // Create community membership
        var member = new CommunityMember
        {
            UserId = user.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(member);
        await Context.SaveChangesAsync();

        // Act
        var statistics = await _userService.GetUserStatisticsAsync(user.Id);

        // Assert
        statistics.Should().NotBeNull();
        statistics.PostsCount.Should().Be(2);
        statistics.CommentsCount.Should().Be(1);
        statistics.FollowersCount.Should().Be(1);
        statistics.FollowingCount.Should().Be(1);
        statistics.CommunitiesCount.Should().Be(1);
        statistics.LikesReceivedCount.Should().Be(1);
    }
}

