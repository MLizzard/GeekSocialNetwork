using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FandomSocialNetwork.API.Controllers;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Controllers;

public class CommunitiesControllerTests : ControllerTestBase
{
    private readonly CommunitiesController _controller;
    private readonly Mock<ICommunityService> _communityServiceMock;

    public CommunitiesControllerTests()
    {
        _communityServiceMock = new Mock<ICommunityService>();
        _controller = new CommunitiesController(_communityServiceMock.Object);
    }

    [Fact]
    public async Task GetAll_ReturnsOk()
    {
        // Arrange
        var communities = new List<Community>
        {
            new Community { Id = 1, Name = "Community 1" },
            new Community { Id = 2, Name = "Community 2" }
        };

        _communityServiceMock.Setup(s => s.GetAllAsync(1, 20))
            .ReturnsAsync(communities);

        // Act
        var result = await _controller.GetAll();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(communities);
    }

    [Fact]
    public async Task GetById_WithValidId_ReturnsOk()
    {
        // Arrange
        var community = new Community
        {
            Id = 1,
            Name = "Test Community",
            Description = "Test Description"
        };

        _communityServiceMock.Setup(s => s.GetByIdAsync(1))
            .ReturnsAsync(community);

        // Act
        var result = await _controller.GetById(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(community);
    }

    [Fact]
    public async Task GetById_WithInvalidId_ReturnsNotFound()
    {
        // Arrange
        _communityServiceMock.Setup(s => s.GetByIdAsync(999))
            .ReturnsAsync((Community?)null);

        // Act
        var result = await _controller.GetById(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetBySlug_WithValidSlug_ReturnsOk()
    {
        // Arrange
        var community = new Community
        {
            Id = 1,
            Name = "Test Community",
            Slug = "test-community"
        };

        _communityServiceMock.Setup(s => s.GetBySlugAsync("test-community"))
            .ReturnsAsync(community);

        // Act
        var result = await _controller.GetBySlug("test-community");

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(community);
    }

    [Fact]
    public async Task Create_WithValidRequest_ReturnsCreated()
    {
        // Arrange
        var userId = "user-id";
        var request = new CreateCommunityRequest
        {
            Name = "New Community",
            Description = "Description",
            IsPublic = true
        };

        var community = new Community
        {
            Id = 1,
            Name = "New Community",
            Description = "Description",
            CreatorId = userId
        };

        SetupAuthorizedUser(_controller, userId);
        _communityServiceMock.Setup(s => s.CreateAsync(request, userId))
            .ReturnsAsync(community);

        // Act
        var result = await _controller.Create(request);

        // Assert
        result.Should().BeOfType<CreatedAtActionResult>();
        var createdResult = result as CreatedAtActionResult;
        createdResult!.Value.Should().BeEquivalentTo(community);
    }

    [Fact]
    public async Task Create_WithNullRequest_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.Create(null);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.Value.Should().Be("Request body is required");
    }

    [Fact]
    public async Task Update_WithValidData_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var request = new UpdateCommunityRequest
        {
            Name = "Updated Community",
            Description = "Updated Description"
        };

        var community = new Community
        {
            Id = 1,
            Name = "Updated Community",
            Description = "Updated Description",
            CreatorId = userId
        };

        SetupAuthorizedUser(_controller, userId);
        _communityServiceMock.Setup(s => s.UpdateAsync(1, request, userId))
            .ReturnsAsync(community);

        // Act
        var result = await _controller.Update(1, request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(community);
    }

    [Fact]
    public async Task Update_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var userId = "user-id";
        var request = new UpdateCommunityRequest
        {
            Name = "Updated Community"
        };

        SetupAuthorizedUser(_controller, userId);
        _communityServiceMock.Setup(s => s.UpdateAsync(999, request, userId))
            .ReturnsAsync((Community?)null);

        // Act
        var result = await _controller.Update(999, request);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Delete_WithValidId_ReturnsNoContent()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _communityServiceMock.Setup(s => s.DeleteAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Delete(1);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_WithNonExistentId_ReturnsNotFound()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _communityServiceMock.Setup(s => s.DeleteAsync(999, userId))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.Delete(999);

        // Assert
        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Join_WithValidId_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _communityServiceMock.Setup(s => s.JoinCommunityAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Join(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Successfully joined community");
    }

    [Fact]
    public async Task Leave_WithValidId_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _communityServiceMock.Setup(s => s.LeaveCommunityAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Leave(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Successfully left community");
    }

    [Fact]
    public async Task GetMembers_ReturnsOk()
    {
        // Arrange
        var members = new List<CommunityMember>
        {
            new CommunityMember { UserId = "user1", Role = CommunityRole.Member },
            new CommunityMember { UserId = "user2", Role = CommunityRole.Member }
        };

        _communityServiceMock.Setup(s => s.GetMembersAsync(1, 1, 20))
            .ReturnsAsync(members);

        // Act
        var result = await _controller.GetMembers(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(members);
    }

    [Fact]
    public async Task Search_ReturnsOk()
    {
        // Arrange
        var communities = new List<Community>
        {
            new Community { Id = 1, Name = "Test Community" }
        };

        _communityServiceMock.Setup(s => s.SearchAsync("test", 1, 20))
            .ReturnsAsync(communities);

        // Act
        var result = await _controller.Search("test");

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(communities);
    }

    [Fact]
    public async Task AdvancedSearch_ReturnsOk()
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
        var result = await _controller.AdvancedSearch(filter);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(communities);
    }

    [Fact]
    public async Task UpdateMemberRole_WithValidData_ReturnsOk()
    {
        // Arrange
        var adminId = "admin-id";
        var memberId = "member-id";
        var request = new UpdateMemberRoleRequest
        {
            Role = CommunityRole.Moderator
        };

        SetupAuthorizedUser(_controller, adminId);
        _communityServiceMock.Setup(s => s.UpdateMemberRoleAsync(1, memberId, CommunityRole.Moderator, adminId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.UpdateMemberRole(1, memberId, request);

        // Assert
        result.Should().BeOfType<OkResult>();
    }

    [Fact]
    public async Task RemoveMember_WithValidData_ReturnsNoContent()
    {
        // Arrange
        var adminId = "admin-id";
        var memberId = "member-id";

        SetupAuthorizedUser(_controller, adminId);
        _communityServiceMock.Setup(s => s.RemoveMemberAsync(1, memberId, adminId))
            .ReturnsAsync(CommunityMemberRemovalResult.Success);

        // Act
        var result = await _controller.RemoveMember(1, memberId);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }
}

