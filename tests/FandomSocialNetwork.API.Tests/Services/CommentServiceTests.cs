using FluentAssertions;
using Moq;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Tests.Helpers;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Services;

public class CommentServiceTests : TestBase
{
    private readonly CommentService _commentService;
    private readonly Mock<INotificationService> _notificationServiceMock;

    public CommentServiceTests()
    {
        _notificationServiceMock = new Mock<INotificationService>();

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

        _commentService = new CommentService(Context, _notificationServiceMock.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsComment()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.GetByIdAsync(comment.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(comment.Id);
        result.Content.Should().Be("Test Comment");
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        // Act
        var result = await _commentService.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_WithInactiveComment_ReturnsNull()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.GetByIdAsync(comment.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByPostAsync_ReturnsTopLevelComments()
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

        var comment1 = new Comment
        {
            Content = "Comment 1",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var comment2 = new Comment
        {
            Content = "Comment 2",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMinutes(1)
        };
        var reply = new Comment
        {
            Content = "Reply",
            AuthorId = user.Id,
            PostId = post.Id,
            ParentCommentId = comment1.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.AddRange(comment1, comment2, reply);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.GetByPostAsync(post.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(c => c.Id == comment1.Id);
        result.Should().Contain(c => c.Id == comment2.Id);
        result.Should().NotContain(c => c.Id == reply.Id); // Replies are not top-level
    }

    [Fact]
    public async Task GetRepliesAsync_ReturnsReplies()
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

        var parentComment = new Comment
        {
            Content = "Parent Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(parentComment);
        await Context.SaveChangesAsync();

        var reply1 = new Comment
        {
            Content = "Reply 1",
            AuthorId = user.Id,
            PostId = post.Id,
            ParentCommentId = parentComment.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var reply2 = new Comment
        {
            Content = "Reply 2",
            AuthorId = user.Id,
            PostId = post.Id,
            ParentCommentId = parentComment.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMinutes(1)
        };
        Context.Comments.AddRange(reply1, reply2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.GetRepliesAsync(parentComment.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(c => c.Id == reply1.Id);
        result.Should().Contain(c => c.Id == reply2.Id);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_CreatesComment()
    {
        // Arrange
        var author = await CreateTestUserAsync("author@example.com", "Author");
        var commenter = await CreateTestUserAsync("commenter@example.com", "Commenter");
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

        var request = new CreateCommentRequest
        {
            Content = "New Comment",
            PostId = post.Id
        };

        // Act
        var result = await _commentService.CreateAsync(request, commenter.Id);

        // Assert
        result.Should().NotBeNull();
        result.Content.Should().Be("New Comment");
        result.AuthorId.Should().Be(commenter.Id);
        result.PostId.Should().Be(post.Id);

        // Verify notification to post author
        _notificationServiceMock.Verify(s => s.CreateAsync(It.Is<CreateNotificationRequest>(
            req => req.UserId == author.Id && req.Type == NotificationType.NewComment)), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenCommentingOwnPost_DoesNotNotify()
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

        var request = new CreateCommentRequest
        {
            Content = "New Comment",
            PostId = post.Id
        };

        // Act
        var result = await _commentService.CreateAsync(request, user.Id);

        // Assert
        result.Should().NotBeNull();
        _notificationServiceMock.Verify(s => s.CreateAsync(It.Is<CreateNotificationRequest>(
            req => req.UserId == user.Id)), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WithParentComment_NotifiesParentAuthor()
    {
        // Arrange
        var postAuthor = await CreateTestUserAsync("postauthor@example.com", "Post Author");
        var commentAuthor = await CreateTestUserAsync("commentauthor@example.com", "Comment Author");
        var replyAuthor = await CreateTestUserAsync("replyauthor@example.com", "Reply Author");
        var community = await CreateTestCommunityAsync(postAuthor.Id, "Test Community", "test-community");
        var post = new Post
        {
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = postAuthor.Id,
            CommunityId = community.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Posts.Add(post);
        await Context.SaveChangesAsync();

        var parentComment = new Comment
        {
            Content = "Parent Comment",
            AuthorId = commentAuthor.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(parentComment);
        await Context.SaveChangesAsync();

        var request = new CreateCommentRequest
        {
            Content = "Reply Comment",
            PostId = post.Id,
            ParentCommentId = parentComment.Id
        };

        // Act
        var result = await _commentService.CreateAsync(request, replyAuthor.Id);

        // Assert
        result.Should().NotBeNull();
        result.ParentCommentId.Should().Be(parentComment.Id);

        // Verify notification to parent comment author
        _notificationServiceMock.Verify(s => s.CreateAsync(It.Is<CreateNotificationRequest>(
            req => req.UserId == commentAuthor.Id && req.Title == "New Reply")), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenReplyingToOwnComment_DoesNotNotify()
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

        var parentComment = new Comment
        {
            Content = "Parent Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(parentComment);
        await Context.SaveChangesAsync();

        var request = new CreateCommentRequest
        {
            Content = "Reply Comment",
            PostId = post.Id,
            ParentCommentId = parentComment.Id
        };

        // Act
        var result = await _commentService.CreateAsync(request, user.Id);

        // Assert
        result.Should().NotBeNull();
        _notificationServiceMock.Verify(s => s.CreateAsync(It.Is<CreateNotificationRequest>(
            req => req.UserId == user.Id && req.Title == "New Reply")), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WithValidUser_UpdatesComment()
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

        var comment = new Comment
        {
            Content = "Old Content",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        var request = new UpdateCommentRequest
        {
            Content = "New Content"
        };

        // Act
        var result = await _commentService.UpdateAsync(comment.Id, request, user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Content.Should().Be("New Content");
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user1.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        var request = new UpdateCommentRequest
        {
            Content = "New Content"
        };

        // Act
        var result = await _commentService.UpdateAsync(comment.Id, request, user2.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithValidUser_DeactivatesComment()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.DeleteAsync(comment.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        var deletedComment = Context.Comments.Find(comment.Id);
        deletedComment!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WithInvalidUser_ReturnsFalse()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user1.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.DeleteAsync(comment.Id, user2.Id);

        // Assert
        result.Should().BeFalse();
        var commentAfter = Context.Comments.Find(comment.Id);
        commentAfter!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task GetCommentCountAsync_ReturnsCorrectCount()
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

        var comment1 = new Comment
        {
            Content = "Comment 1",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var comment2 = new Comment
        {
            Content = "Comment 2",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        var inactiveComment = new Comment
        {
            Content = "Inactive Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.AddRange(comment1, comment2, inactiveComment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.GetCommentCountAsync(post.Id);

        // Assert
        result.Should().Be(2);
    }

    [Fact]
    public async Task LikeAsync_WithValidData_CreatesLike()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = author.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.LikeAsync(comment.Id, liker.Id);

        // Assert
        result.Should().BeTrue();
        var like = Context.CommentLikes.FirstOrDefault(cl => cl.CommentId == comment.Id && cl.UserId == liker.Id);
        like.Should().NotBeNull();

        _notificationServiceMock.Verify(s => s.CreateAsync(It.Is<CreateNotificationRequest>(
            req => req.UserId == author.Id && req.Type == NotificationType.NewLike)), Times.Once);
    }

    [Fact]
    public async Task LikeAsync_WhenAlreadyLiked_ReturnsFalse()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        
        var existingLike = new CommentLike
        {
            UserId = user.Id,
            CommentId = comment.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.CommentLikes.Add(existingLike);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.LikeAsync(comment.Id, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task LikeAsync_WhenLikingOwnComment_DoesNotNotify()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.LikeAsync(comment.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        _notificationServiceMock.Verify(s => s.CreateAsync(It.Is<CreateNotificationRequest>(
            req => req.UserId == user.Id)), Times.Never);
    }

    [Fact]
    public async Task LikeAsync_WithInactiveComment_ReturnsFalse()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = false,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.LikeAsync(comment.Id, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task UnlikeAsync_WithExistingLike_RemovesLike()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        
        var like = new CommentLike
        {
            UserId = user.Id,
            CommentId = comment.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.CommentLikes.Add(like);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.UnlikeAsync(comment.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        var remainingLike = Context.CommentLikes.FirstOrDefault(cl => cl.CommentId == comment.Id && cl.UserId == user.Id);
        remainingLike.Should().BeNull();
    }

    [Fact]
    public async Task UnlikeAsync_WithNonExistentLike_ReturnsFalse()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.UnlikeAsync(comment.Id, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task IsLikedAsync_WhenLiked_ReturnsTrue()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        
        var like = new CommentLike
        {
            UserId = user.Id,
            CommentId = comment.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.CommentLikes.Add(like);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.IsLikedAsync(comment.Id, user.Id);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task IsLikedAsync_WhenNotLiked_ReturnsFalse()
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

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.IsLikedAsync(comment.Id, user.Id);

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
        await Context.SaveChangesAsync();

        var comment = new Comment
        {
            Content = "Test Comment",
            AuthorId = user.Id,
            PostId = post.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Comments.Add(comment);
        
        var like1 = new CommentLike
        {
            UserId = liker1.Id,
            CommentId = comment.Id,
            CreatedAt = DateTime.UtcNow
        };
        var like2 = new CommentLike
        {
            UserId = liker2.Id,
            CommentId = comment.Id,
            CreatedAt = DateTime.UtcNow
        };
        Context.CommentLikes.AddRange(like1, like2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _commentService.GetLikeCountAsync(comment.Id);

        // Assert
        result.Should().Be(2);
    }
}

