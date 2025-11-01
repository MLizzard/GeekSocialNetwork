using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FandomSocialNetwork.API.Controllers;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Controllers;

public class PostsControllerTests : ControllerTestBase
{
    private readonly PostsController _controller;
    private readonly Mock<IPostService> _postServiceMock;

    public PostsControllerTests()
    {
        _postServiceMock = new Mock<IPostService>();
        _controller = new PostsController(_postServiceMock.Object);
    }

    [Fact]
    public async Task GetById_WithValidId_ReturnsOk()
    {
        // Arrange
        var post = new Post
        {
            Id = 1,
            Title = "Test Post",
            Content = "Test Content",
            AuthorId = "user-id",
            CommunityId = 1
        };

        _postServiceMock.Setup(s => s.GetByIdAsync(1))
            .ReturnsAsync(post);

        // Act
        var result = await _controller.GetById(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(post);
    }

    [Fact]
    public async Task GetById_WithInvalidId_ReturnsNotFound()
    {
        // Arrange
        _postServiceMock.Setup(s => s.GetByIdAsync(999))
            .ReturnsAsync((Post?)null);

        // Act
        var result = await _controller.GetById(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetByCommunity_ReturnsOk()
    {
        // Arrange
        var posts = new List<Post>
        {
            new Post { Id = 1, Title = "Post 1" },
            new Post { Id = 2, Title = "Post 2" }
        };

        _postServiceMock.Setup(s => s.GetByCommunityAsync(1, 1, 20))
            .ReturnsAsync(posts);

        // Act
        var result = await _controller.GetByCommunity(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(posts);
    }

    [Fact]
    public async Task GetByUser_ReturnsOk()
    {
        // Arrange
        var posts = new List<Post>
        {
            new Post { Id = 1, Title = "Post 1" }
        };

        _postServiceMock.Setup(s => s.GetByUserAsync("user-id", 1, 20))
            .ReturnsAsync(posts);

        // Act
        var result = await _controller.GetByUser("user-id");

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(posts);
    }

    [Fact]
    public async Task GetFeed_WithAuthorizedUser_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var posts = new List<Post>
        {
            new Post { Id = 1, Title = "Feed Post" }
        };

        SetupAuthorizedUser(_controller, userId);
        _postServiceMock.Setup(s => s.GetFeedAsync(userId, 1, 20))
            .ReturnsAsync(posts);

        // Act
        var result = await _controller.GetFeed();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(posts);
    }

    [Fact]
    public async Task Create_WithValidRequest_ReturnsCreated()
    {
        // Arrange
        var userId = "user-id";
        var request = new CreatePostRequest
        {
            Title = "New Post",
            Content = "Content",
            CommunityId = 1
        };

        var post = new Post
        {
            Id = 1,
            Title = "New Post",
            Content = "Content",
            AuthorId = userId,
            CommunityId = 1
        };

        SetupAuthorizedUser(_controller, userId);
        _postServiceMock.Setup(s => s.CreateAsync(request, userId))
            .ReturnsAsync(post);

        // Act
        var result = await _controller.Create(request);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdResult = result as CreatedAtActionResult;
        createdResult!.Value.Should().BeEquivalentTo(post);
    }

    [Fact]
    public async Task Update_WithValidData_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var request = new UpdatePostFormRequest
        {
            Title = "Updated Post",
            Content = "Updated Content"
        };

        var post = new Post
        {
            Id = 1,
            Title = "Updated Post",
            Content = "Updated Content",
            AuthorId = userId
        };

        SetupAuthorizedUser(_controller, userId);
        _postServiceMock.Setup(s => s.UpdateAsync(1, request, userId))
            .ReturnsAsync(post);

        // Act
        var result = await _controller.Update(1, request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(post);
    }

    [Fact]
    public async Task Delete_WithValidId_ReturnsNoContent()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _postServiceMock.Setup(s => s.DeleteAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Delete(1);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Like_WithValidId_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _postServiceMock.Setup(s => s.LikePostAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Like(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Post liked successfully");
    }

    [Fact]
    public async Task Unlike_WithValidId_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _postServiceMock.Setup(s => s.UnlikePostAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Unlike(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Post unliked successfully");
    }

    [Fact]
    public async Task GetLikeCount_ReturnsOk()
    {
        // Arrange
        _postServiceMock.Setup(s => s.GetLikeCountAsync(1))
            .ReturnsAsync(10);

        // Act
        var result = await _controller.GetLikeCount(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task IsLiked_WithAuthorizedUser_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _postServiceMock.Setup(s => s.IsLikedByUserAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.IsLiked(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task Search_ReturnsOk()
    {
        // Arrange
        var filter = new PostSearchFilter
        {
            Query = "test",
            Page = 1,
            PageSize = 20
        };

        var posts = new List<Post>
        {
            new Post { Id = 1, Title = "Test Post" }
        };

        _postServiceMock.Setup(s => s.SearchAsync(filter))
            .ReturnsAsync(posts);

        // Act
        var result = await _controller.Search(filter);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(posts);
    }
}

