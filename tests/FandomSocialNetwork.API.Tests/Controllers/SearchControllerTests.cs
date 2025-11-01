using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FandomSocialNetwork.API.Controllers;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Controllers;

public class SearchControllerTests
{
    private readonly SearchController _controller;
    private readonly Mock<IPostService> _postServiceMock;
    private readonly Mock<ICommunityService> _communityServiceMock;
    private readonly Mock<IUserService> _userServiceMock;

    public SearchControllerTests()
    {
        _postServiceMock = new Mock<IPostService>();
        _communityServiceMock = new Mock<ICommunityService>();
        _userServiceMock = new Mock<IUserService>();
        _controller = new SearchController(
            _postServiceMock.Object,
            _communityServiceMock.Object,
            _userServiceMock.Object);
    }

    [Fact]
    public async Task SearchPosts_ReturnsOk()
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
        var result = await _controller.SearchPosts(filter);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(posts);
    }

    [Fact]
    public async Task SearchCommunities_ReturnsOk()
    {
        // Arrange
        var filter = new CommunitySearchFilter
        {
            Query = "test",
            Page = 1,
            PageSize = 20
        };

        var communities = new List<Community>
        {
            new Community { Id = 1, Name = "Test Community" }
        };

        _communityServiceMock.Setup(s => s.SearchAsync(filter))
            .ReturnsAsync(communities);

        // Act
        var result = await _controller.SearchCommunities(filter);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(communities);
    }

    [Fact]
    public async Task SearchUsers_ReturnsOk()
    {
        // Arrange
        var users = new List<ApplicationUser>
        {
            new ApplicationUser { Id = "1", DisplayName = "Test User" }
        };

        _userServiceMock.Setup(s => s.SearchAsync("test", 1, 20))
            .ReturnsAsync(users);

        // Act
        var result = await _controller.SearchUsers("test");

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(users);
    }

    [Fact]
    public async Task SearchAll_ReturnsOk()
    {
        // Arrange
        var posts = new List<Post> { new Post { Id = 1, Title = "Post" } };
        var communities = new List<Community> { new Community { Id = 1, Name = "Community" } };
        var users = new List<ApplicationUser> { new ApplicationUser { Id = "1", DisplayName = "User" } };

        _postServiceMock.Setup(s => s.SearchAsync(It.IsAny<PostSearchFilter>()))
            .ReturnsAsync(posts);
        _communityServiceMock.Setup(s => s.SearchAsync(It.IsAny<CommunitySearchFilter>()))
            .ReturnsAsync(communities);
        _userServiceMock.Setup(s => s.SearchAsync("test", 1, 10))
            .ReturnsAsync(users);

        // Act
        var result = await _controller.SearchAll("test");

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().NotBeNull();
    }
}

