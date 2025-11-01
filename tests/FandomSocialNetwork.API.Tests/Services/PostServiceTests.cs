using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Moq;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Tests.Helpers;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Services;

public class PostServiceTests : TestBase
{
    private readonly PostService _postService;
    private readonly Mock<INotificationService> _notificationServiceMock;
    private readonly Mock<IFileUploadService> _fileUploadServiceMock;

    public PostServiceTests()
    {
        _notificationServiceMock = new Mock<INotificationService>();
        _fileUploadServiceMock = new Mock<IFileUploadService>();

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

        _postService = new PostService(
            Context,
            _notificationServiceMock.Object,
            _fileUploadServiceMock.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsPost()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.GetByIdAsync(post.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(post.Id);
        result.Title.Should().Be("Test Post");
        result.Content.Should().Be("Test Content");
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        // Act
        var result = await _postService.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_WithInactivePost_ReturnsNull()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.GetByIdAsync(post.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByCommunityAsync_ReturnsPosts()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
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
            CreatedAt = DateTime.UtcNow.AddMinutes(1)
        };
        Context.Posts.AddRange(post1, post2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.GetByCommunityAsync(community.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(p => p.Id == post1.Id);
        result.Should().Contain(p => p.Id == post2.Id);
    }

    [Fact]
    public async Task GetByUserAsync_ReturnsUserPosts()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community = await CreateTestCommunityAsync(user1.Id, "Test Community", "test-community");
        var post1 = new Post
        {
            Title = "Post 1",
            Content = "Content 1",
            AuthorId = user1.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var post2 = new Post
        {
            Title = "Post 2",
            Content = "Content 2",
            AuthorId = user2.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.AddRange(post1, post2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.GetByUserAsync(user1.Id);

        // Assert
        result.Should().HaveCount(1);
        result.Should().Contain(p => p.Id == post1.Id);
        result.Should().NotContain(p => p.Id == post2.Id);
    }

    [Fact]
    public async Task GetFeedAsync_ReturnsPostsFromUserCommunities()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var community1 = await CreateTestCommunityAsync(creator.Id, "Community 1", "community-1");
        var community2 = await CreateTestCommunityAsync(creator.Id, "Community 2", "community-2");
        
        // User is member of community1
        var membership = new CommunityMember
        {
            UserId = user.Id,
            CommunityId = community1.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(membership);
        await Context.SaveChangesAsync();

        var post1 = new Post
        {
            Title = "Post 1",
            Content = "Content 1",
            AuthorId = creator.Id,
            CommunityId = community1.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var post2 = new Post
        {
            Title = "Post 2",
            Content = "Content 2",
            AuthorId = creator.Id,
            CommunityId = community2.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.AddRange(post1, post2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.GetFeedAsync(user.Id);

        // Assert
        result.Should().Contain(p => p.Id == post1.Id);
        result.Should().NotContain(p => p.Id == post2.Id);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_CreatesPost()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var request = new CreatePostRequest
        {
            Title = "New Post",
            Content = "New Content",
            CommunityId = community.Id,
            Type = PostType.Text
        };

        // Act
        var result = await _postService.CreateAsync(request, user.Id);

        // Assert
        result.Should().NotBeNull();
        result.Title.Should().Be("New Post");
        result.Content.Should().Be("New Content");
        result.AuthorId.Should().Be(user.Id);
        result.CommunityId.Should().Be(community.Id);
    }

    [Fact]
    public async Task CreateAsync_WithNonMember_ThrowsException()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var request = new CreatePostRequest
        {
            Title = "New Post",
            Content = "New Content",
            CommunityId = community.Id,
            Type = PostType.Text
        };

        // Act & Assert
        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => _postService.CreateAsync(request, user.Id));
    }

    [Fact]
    public async Task CreateAsync_WithFormRequest_UploadsFiles()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var imageFile = new Mock<IFormFile>();
        imageFile.Setup(f => f.FileName).Returns("image.jpg");
        imageFile.Setup(f => f.Length).Returns(1024);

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

        var request = new CreatePostFormRequest
        {
            Title = "New Post",
            Content = "New Content",
            CommunityId = community.Id,
            ImageFile = imageFile.Object,
            Type = PostType.Text
        };

        // Act
        var result = await _postService.CreateAsync(request, user.Id);

        // Assert
        result.Should().NotBeNull();
        result.ImageUrl.Should().Be("https://example.com/image.jpg");
        result.Type.Should().Be(PostType.Image);
        _fileUploadServiceMock.Verify(s => s.UploadImageAsync(imageFile.Object), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WithValidUser_UpdatesPost()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Old Title",
            Content = "Old Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        var request = new UpdatePostRequest
        {
            Title = "New Title",
            Content = "New Content"
        };

        // Act
        var result = await _postService.UpdateAsync(post.Id, request, user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Title.Should().Be("New Title");
        result.Content.Should().Be("New Content");
        result.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_WithInvalidUser_ReturnsNull()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community = await CreateTestCommunityAsync(user1.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user1.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        var request = new UpdatePostRequest { Title = "New Title" };

        // Act
        var result = await _postService.UpdateAsync(post.Id, request, user2.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithAuthor_DeactivatesPost()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.DeleteAsync(post.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        var deletedPost = Context.Posts.Find(post.Id);
        deletedPost!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WithAdmin_DeactivatesPost()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var admin = await CreateTestUserAsync("admin@example.com", "Admin");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = creator.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        
        var membership = new CommunityMember
        {
            UserId = admin.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Admin,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(membership);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.DeleteAsync(post.Id, admin.Id);

        // Assert
        result.Should().BeTrue();
        var deletedPost = Context.Posts.Find(post.Id);
        deletedPost!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WithModerator_DeactivatesPost()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var moderator = await CreateTestUserAsync("moderator@example.com", "Moderator");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = creator.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        
        var membership = new CommunityMember
        {
            UserId = moderator.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Moderator,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(membership);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.DeleteAsync(post.Id, moderator.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteAsync_WithUnauthorizedUser_ReturnsFalse()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = creator.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.DeleteAsync(post.Id, user.Id);

        // Assert
        result.Should().BeFalse();
        var postAfter = Context.Posts.Find(post.Id);
        postAfter!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task LikePostAsync_WithValidData_CreatesLike()
    {
        // Arrange
        var author = await CreateTestUserAsync("author@example.com", "Author");
        var liker = await CreateTestUserAsync("liker@example.com", "Liker");
        var community = await CreateTestCommunityAsync(author.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = author.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.LikePostAsync(post.Id, liker.Id);

        // Assert
        result.Should().BeTrue();
        var like = Context.Likes.FirstOrDefault(l => l.PostId == post.Id && l.UserId == liker.Id);
        like.Should().NotBeNull();

        _notificationServiceMock.Verify(s => s.CreateAsync(It.Is<CreateNotificationRequest>(
            req => req.UserId == author.Id && req.Type == NotificationType.NewLike)), Times.Once);
    }

    [Fact]
    public async Task LikePostAsync_WhenAlreadyLiked_ReturnsFalse()
    {
        // Arrange
        var author = await CreateTestUserAsync("author@example.com", "Author");
        var liker = await CreateTestUserAsync("liker@example.com", "Liker");
        var community = await CreateTestCommunityAsync(author.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = author.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        
        var existingLike = new Like
        {
            UserId = liker.Id,
            PostId = post.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Likes.Add(existingLike);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.LikePostAsync(post.Id, liker.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task LikePostAsync_WhenLikingOwnPost_DoesNotNotify()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.LikePostAsync(post.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        _notificationServiceMock.Verify(s => s.CreateAsync(It.IsAny<CreateNotificationRequest>()), Times.Never);
    }

    [Fact]
    public async Task UnlikePostAsync_WithExistingLike_RemovesLike()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        
        var like = new Like
        {
            UserId = user.Id,
            PostId = post.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Likes.Add(like);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.UnlikePostAsync(post.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        var remainingLike = Context.Likes.FirstOrDefault(l => l.PostId == post.Id && l.UserId == user.Id);
        remainingLike.Should().BeNull();
    }

    [Fact]
    public async Task UnlikePostAsync_WithNonExistentLike_ReturnsFalse()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.UnlikePostAsync(post.Id, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsLikedByUserAsync_WhenLiked_ReturnsTrue()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        
        var like = new Like
        {
            UserId = user.Id,
            PostId = post.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Likes.Add(like);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.IsLikedByUserAsync(post.Id, user.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsLikedByUserAsync_WhenNotLiked_ReturnsFalse()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.IsLikedByUserAsync(post.Id, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetLikeCountAsync_ReturnsCorrectCount()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var liker1 = await CreateTestUserAsync("liker1@example.com", "Liker 1");
        var liker2 = await CreateTestUserAsync("liker2@example.com", "Liker 2");
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        
        var like1 = new Like
        {
            UserId = liker1.Id,
            PostId = post.Id,
            CreatedAt = DateTime.UtcNow
        };
        var like2 = new Like
        {
            UserId = liker2.Id,
            PostId = post.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.Likes.AddRange(like1, like2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _postService.GetLikeCountAsync(post.Id);

        // Assert
        result.Should().Be(2);
    }

    [Fact]
    public async Task SearchAsync_WithQuery_FiltersPosts()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post1 = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var post2 = new Post
        {
            Title = "Another Post",
            Content = "Another Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.AddRange(post1, post2);
        await Context.SaveChangesAsync();

        // Act
        var filter = new PostSearchFilter
        {
            Query = "Test",
            Page = 1,
            PageSize = 20
        };
        var result = await _postService.SearchAsync(filter);

        // Assert
        result.Should().Contain(p => p.Id == post1.Id);
        result.Should().NotContain(p => p.Id == post2.Id);
    }

    [Fact]
    public async Task SearchAsync_WithCommunityFilter_FiltersByCommunity()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community1 = await CreateTestCommunityAsync(user.Id, "Community 1", "community-1");
        var community2 = await CreateTestCommunityAsync(user.Id, "Community 2", "community-2");
        var post1 = new Post
        {
            Title = "Post 1",
            Content = "Content 1",
            AuthorId = user.Id,
            CommunityId = community1.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var post2 = new Post
        {
            Title = "Post 2",
            Content = "Content 2",
            AuthorId = user.Id,
            CommunityId = community2.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.AddRange(post1, post2);
        await Context.SaveChangesAsync();

        // Act
        var filter = new PostSearchFilter
        {
            CommunityId = community1.Id,
            Page = 1,
            PageSize = 20
        };
        var result = await _postService.SearchAsync(filter);

        // Assert
        result.Should().Contain(p => p.Id == post1.Id);
        result.Should().NotContain(p => p.Id == post2.Id);
    }

    [Fact]
    public async Task SearchAsync_WithTypeFilter_FiltersByType()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post1 = new Post
        {
            Title = "Text Post",
            Content = "Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            Type = PostType.Text,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var post2 = new Post
        {
            Title = "Image Post",
            Content = "Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            Type = PostType.Image,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.AddRange(post1, post2);
        await Context.SaveChangesAsync();

        // Act
        var filter = new PostSearchFilter
        {
            Type = PostType.Image,
            Page = 1,
            PageSize = 20
        };
        var result = await _postService.SearchAsync(filter);

        // Assert
        result.Should().Contain(p => p.Id == post2.Id);
        result.Should().NotContain(p => p.Id == post1.Id);
    }

    [Fact]
    public async Task SearchAsync_WithSorting_SortsPosts()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var post1 = new Post
        {
            Title = "Post 1",
            Content = "Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMinutes(1)
        };
        var post2 = new Post
        {
            Title = "Post 2",
            Content = "Content",
            AuthorId = user.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.AddRange(post1, post2);
        await Context.SaveChangesAsync();

        // Act
        var filter = new PostSearchFilter
        {
            SortBy = "date",
            SortOrder = "asc",
            Page = 1,
            PageSize = 20
        };
        var result = await _postService.SearchAsync(filter);

        // Assert
        result.Should().NotBeEmpty();
        var resultList = result.ToList();
        resultList[0].Id.Should().Be(post2.Id); // Older post first
    }
}

