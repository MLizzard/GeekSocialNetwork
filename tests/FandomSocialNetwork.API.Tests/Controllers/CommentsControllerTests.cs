using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FandomSocialNetwork.API.Controllers;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Controllers;

public class CommentsControllerTests : ControllerTestBase
{
    private readonly CommentsController _controller;
    private readonly Mock<ICommentService> _commentServiceMock;

    public CommentsControllerTests()
    {
        _commentServiceMock = new Mock<ICommentService>();
        _controller = new CommentsController(_commentServiceMock.Object);
    }

    [Fact]
    public async Task GetById_WithValidId_ReturnsOk()
    {
        // Arrange
        var comment = new Comment
        {
            Id = 1,
            Content = "Test Comment",
            AuthorId = "user-id",
            PostId = 1
        };

        _commentServiceMock.Setup(s => s.GetByIdAsync(1))
            .ReturnsAsync(comment);

        // Act
        var result = await _controller.GetById(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(comment);
    }

    [Fact]
    public async Task GetByPost_ReturnsOk()
    {
        // Arrange
        var comments = new List<Comment>
        {
            new Comment { Id = 1, Content = "Comment 1" },
            new Comment { Id = 2, Content = "Comment 2" }
        };

        _commentServiceMock.Setup(s => s.GetByPostAsync(1, 1, 20))
            .ReturnsAsync(comments);

        // Act
        var result = await _controller.GetByPost(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(comments);
    }

    [Fact]
    public async Task Create_WithValidRequest_ReturnsCreated()
    {
        // Arrange
        var userId = "user-id";
        var request = new CreateCommentRequest
        {
            Content = "New Comment",
            PostId = 1
        };

        var comment = new Comment
        {
            Id = 1,
            Content = "New Comment",
            AuthorId = userId,
            PostId = 1
        };

        SetupAuthorizedUser(_controller, userId);
        _commentServiceMock.Setup(s => s.CreateAsync(request, userId))
            .ReturnsAsync(comment);

        // Act
        var result = await _controller.Create(request);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdResult = result as CreatedAtActionResult;
        createdResult!.Value.Should().BeEquivalentTo(comment);
    }

    [Fact]
    public async Task Update_WithValidData_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var request = new UpdateCommentRequest
        {
            Content = "Updated Comment"
        };

        var comment = new Comment
        {
            Id = 1,
            Content = "Updated Comment",
            AuthorId = userId
        };

        SetupAuthorizedUser(_controller, userId);
        _commentServiceMock.Setup(s => s.UpdateAsync(1, request, userId))
            .ReturnsAsync(comment);

        // Act
        var result = await _controller.Update(1, request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(comment);
    }

    [Fact]
    public async Task Delete_WithValidId_ReturnsNoContent()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _commentServiceMock.Setup(s => s.DeleteAsync(1, userId))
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
        _commentServiceMock.Setup(s => s.LikeAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Like(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Comment liked successfully");
    }

    [Fact]
    public async Task GetLikeCount_ReturnsOk()
    {
        // Arrange
        _commentServiceMock.Setup(s => s.GetLikeCountAsync(1))
            .ReturnsAsync(5);

        // Act
        var result = await _controller.GetLikeCount(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }
}

