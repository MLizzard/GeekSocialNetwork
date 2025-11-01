using FluentAssertions;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Tests.Helpers;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Services;

public class CommunityServiceTests : TestBase
{
    private readonly CommunityService _communityService;

    public CommunityServiceTests()
    {
        _communityService = new CommunityService(Context);
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsCommunity()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");

        // Act
        var result = await _communityService.GetByIdAsync(community.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(community.Id);
        result.Name.Should().Be("Test Community");
        result.Slug.Should().Be("test-community");
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        // Act
        var result = await _communityService.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByIdAsync_WithInactiveCommunity_ReturnsNull()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        community.IsActive = false;
        Context.Communities.Update(community);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.GetByIdAsync(community.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetBySlugAsync_WithValidSlug_ReturnsCommunity()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");

        // Act
        var result = await _communityService.GetBySlugAsync("test-community");

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(community.Id);
        result.Slug.Should().Be("test-community");
    }

    [Fact]
    public async Task GetBySlugAsync_WithInvalidSlug_ReturnsNull()
    {
        // Act
        var result = await _communityService.GetBySlugAsync("nonexistent-slug");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ReturnsActiveCommunities()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community1 = await CreateTestCommunityAsync(user.Id, "Community 1", "community-1");
        var community2 = await CreateTestCommunityAsync(user.Id, "Community 2", "community-2");
        var inactiveCommunity = await CreateTestCommunityAsync(user.Id, "Inactive Community", "inactive-community");
        inactiveCommunity.IsActive = false;
        Context.Communities.Update(inactiveCommunity);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.GetAllAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(c => c.Id == community1.Id);
        result.Should().Contain(c => c.Id == community2.Id);
        result.Should().NotContain(c => c.Id == inactiveCommunity.Id);
    }

    [Fact]
    public async Task GetAllAsync_WithPagination_ReturnsCorrectPage()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        for (int i = 1; i <= 25; i++)
        {
            await CreateTestCommunityAsync(user.Id, $"Community {i}", $"community-{i}");
        }

        // Act
        var page1 = await _communityService.GetAllAsync(page: 1, pageSize: 10);
        var page2 = await _communityService.GetAllAsync(page: 2, pageSize: 10);

        // Assert
        page1.Should().HaveCount(10);
        page2.Should().HaveCount(10);
        page1.Should().NotIntersectWith(page2);
    }

    [Fact]
    public async Task SearchAsync_WithMatchingQuery_ReturnsCommunities()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community1 = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        community1.Description = "This is a test description";
        var community2 = await CreateTestCommunityAsync(user.Id, "Another Community", "another-community");
        Context.Communities.Update(community1);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.SearchAsync("Test");

        // Assert
        result.Should().NotBeEmpty();
        result.Should().Contain(c => c.Id == community1.Id);
    }

    [Fact]
    public async Task SearchAsync_WithFilter_AppliesFilters()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community1 = await CreateTestCommunityAsync(user1.Id, "Public Community", "public-community");
        community1.IsPublic = true;
        var community2 = await CreateTestCommunityAsync(user2.Id, "Private Community", "private-community");
        community2.IsPublic = false;
        Context.Communities.UpdateRange(community1, community2);
        await Context.SaveChangesAsync();

        // Act
        var publicFilter = new CommunitySearchFilter
        {
            IsPublic = true,
            Page = 1,
            PageSize = 20
        };
        var result = await _communityService.SearchAsync(publicFilter);

        // Assert
        result.Should().Contain(c => c.Id == community1.Id);
        result.Should().NotContain(c => c.Id == community2.Id);
    }

    [Fact]
    public async Task SearchAsync_WithCreatorFilter_ReturnsCreatorCommunities()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community1 = await CreateTestCommunityAsync(user1.Id, "Community 1", "community-1");
        var community2 = await CreateTestCommunityAsync(user2.Id, "Community 2", "community-2");

        // Act
        var filter = new CommunitySearchFilter
        {
            CreatorId = user1.Id,
            Page = 1,
            PageSize = 20
        };
        var result = await _communityService.SearchAsync(filter);

        // Assert
        result.Should().Contain(c => c.Id == community1.Id);
        result.Should().NotContain(c => c.Id == community2.Id);
    }

    [Fact]
    public async Task SearchAsync_WithDateFilter_ReturnsFilteredCommunities()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var oldDate = DateTime.UtcNow.AddDays(-10);
        var community1 = await CreateTestCommunityAsync(user.Id, "Old Community", "old-community");
        community1.CreatedAt = oldDate;
        var community2 = await CreateTestCommunityAsync(user.Id, "New Community", "new-community");
        community2.CreatedAt = DateTime.UtcNow;
        Context.Communities.UpdateRange(community1, community2);
        await Context.SaveChangesAsync();

        // Act
        var filter = new CommunitySearchFilter
        {
            FromDate = DateTime.UtcNow.AddDays(-5),
            Page = 1,
            PageSize = 20
        };
        var result = await _communityService.SearchAsync(filter);

        // Assert
        result.Should().Contain(c => c.Id == community2.Id);
        result.Should().NotContain(c => c.Id == community1.Id);
    }

    [Fact]
    public async Task SearchAsync_WithSorting_ReturnsSortedCommunities()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community1 = await CreateTestCommunityAsync(user.Id, "Alpha Community", "alpha-community");
        var community2 = await CreateTestCommunityAsync(user.Id, "Beta Community", "beta-community");
        var community3 = await CreateTestCommunityAsync(user.Id, "Gamma Community", "gamma-community");

        // Act
        var filter = new CommunitySearchFilter
        {
            SortBy = "name",
            SortOrder = "asc",
            Page = 1,
            PageSize = 20
        };
        var result = await _communityService.SearchAsync(filter);

        // Assert
        result.Should().NotBeEmpty();
        var resultList = result.ToList();
        resultList[0].Name.Should().Be("Alpha Community");
    }

    [Fact]
    public async Task CreateAsync_CreatesCommunityWithUniqueSlug()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var request = new CreateCommunityRequest
        {
            Name = "Test Community",
            Description = "Test Description",
            IsPublic = true
        };

        // Act
        var result = await _communityService.CreateAsync(request, user.Id);

        // Assert
        result.Should().NotBeNull();
        result.Name.Should().Be("Test Community");
        result.Description.Should().Be("Test Description");
        result.Slug.Should().Be("test-community");
        result.CreatorId.Should().Be(user.Id);
        result.IsPublic.Should().BeTrue();

        // Verify creator is added as admin
        var membership = Context.CommunityMembers
            .FirstOrDefault(cm => cm.CommunityId == result.Id && cm.UserId == user.Id);
        membership.Should().NotBeNull();
        membership!.Role.Should().Be(CommunityRole.Admin);
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateName_GeneratesUniqueSlug()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var existingCommunity = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");
        var request = new CreateCommunityRequest
        {
            Name = "Test Community",
            Description = "Another Description",
            IsPublic = true
        };

        // Act
        var result = await _communityService.CreateAsync(request, user.Id);

        // Assert
        result.Should().NotBeNull();
        result.Slug.Should().Be("test-community-1");
    }

    [Fact]
    public async Task UpdateAsync_WithValidUser_UpdatesCommunity()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Old Name", "old-name");
        var request = new UpdateCommunityRequest
        {
            Name = "New Name",
            Description = "New Description",
            IsPublic = false
        };

        // Act
        var result = await _communityService.UpdateAsync(community.Id, request, user.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("New Name");
        result.Description.Should().Be("New Description");
        result.IsPublic.Should().BeFalse();
        result.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_WithInvalidUser_ReturnsNull()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community = await CreateTestCommunityAsync(user1.Id, "Test Community", "test-community");
        var request = new UpdateCommunityRequest { Name = "New Name" };

        // Act
        var result = await _communityService.UpdateAsync(community.Id, request, user2.Id);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithValidUser_DeactivatesCommunity()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var community = await CreateTestCommunityAsync(user.Id, "Test Community", "test-community");

        // Act
        var result = await _communityService.DeleteAsync(community.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        var deletedCommunity = Context.Communities.Find(community.Id);
        deletedCommunity!.IsActive.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WithInvalidUser_ReturnsFalse()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community = await CreateTestCommunityAsync(user1.Id, "Test Community", "test-community");

        // Act
        var result = await _communityService.DeleteAsync(community.Id, user2.Id);

        // Assert
        result.Should().BeFalse();
        var communityAfter = Context.Communities.Find(community.Id);
        communityAfter!.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task JoinCommunityAsync_WithValidData_AddsMember()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");

        // Act
        var result = await _communityService.JoinCommunityAsync(community.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        var membership = Context.CommunityMembers
            .FirstOrDefault(cm => cm.CommunityId == community.Id && cm.UserId == user.Id);
        membership.Should().NotBeNull();
        membership!.Role.Should().Be(CommunityRole.Member);
    }

    [Fact]
    public async Task JoinCommunityAsync_WhenAlreadyMember_ReturnsFalse()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var membership = new CommunityMember
        {
            UserId = user.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(membership);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.JoinCommunityAsync(community.Id, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task LeaveCommunityAsync_WithValidMembership_RemovesMember()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var membership = new CommunityMember
        {
            UserId = user.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(membership);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.LeaveCommunityAsync(community.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        var remainingMembership = Context.CommunityMembers
            .FirstOrDefault(cm => cm.CommunityId == community.Id && cm.UserId == user.Id);
        remainingMembership.Should().BeNull();
    }

    [Fact]
    public async Task LeaveCommunityAsync_WithNonExistentMembership_ReturnsFalse()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");

        // Act
        var result = await _communityService.LeaveCommunityAsync(community.Id, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetMembersAsync_ReturnsMembers()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");

        var membership1 = new CommunityMember
        {
            UserId = user1.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        var membership2 = new CommunityMember
        {
            UserId = user2.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow.AddMinutes(1)
        };
        Context.CommunityMembers.AddRange(membership1, membership2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.GetMembersAsync(community.Id);

        // Assert
        result.Count().Should().BeGreaterThanOrEqualTo(2); // At least 2 members (creator is admin + 2 added)
        result.Should().Contain(m => m.UserId == user1.Id);
        result.Should().Contain(m => m.UserId == user2.Id);
    }

    [Fact]
    public async Task UpdateMemberRoleAsync_WithAdminUser_UpdatesRole()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        // Create community using service to ensure creator is added as admin
        var createRequest = new CreateCommunityRequest
        {
            Name = "Test Community",
            Description = "Test Description",
            IsPublic = true
        };
        var community = await _communityService.CreateAsync(createRequest, creator.Id);
        
        var membership = new CommunityMember
        {
            UserId = user.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(membership);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.UpdateMemberRoleAsync(
            community.Id, user.Id, CommunityRole.Moderator, creator.Id);

        // Assert
        result.Should().BeTrue();
        var updatedMembership = Context.CommunityMembers
            .FirstOrDefault(cm => cm.CommunityId == community.Id && cm.UserId == user.Id);
        updatedMembership!.Role.Should().Be(CommunityRole.Moderator);
    }

    [Fact]
    public async Task UpdateMemberRoleAsync_WithNonAdminUser_ReturnsFalse()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var membership1 = new CommunityMember
        {
            UserId = user1.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        var membership2 = new CommunityMember
        {
            UserId = user2.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.AddRange(membership1, membership2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.UpdateMemberRoleAsync(
            community.Id, user2.Id, CommunityRole.Moderator, user1.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task RemoveMemberAsync_WithAdminUser_RemovesMember()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var membership = new CommunityMember
        {
            UserId = user.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(membership);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.RemoveMemberAsync(community.Id, user.Id, creator.Id);

        // Assert
        result.Should().Be(CommunityMemberRemovalResult.Success);
        var remainingMembership = Context.CommunityMembers
            .FirstOrDefault(cm => cm.CommunityId == community.Id && cm.UserId == user.Id);
        remainingMembership.Should().BeNull();
    }

    [Fact]
    public async Task RemoveMemberAsync_WithNonAdminUser_ReturnsForbidden()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");
        var membership1 = new CommunityMember
        {
            UserId = user1.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        var membership2 = new CommunityMember
        {
            UserId = user2.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.AddRange(membership1, membership2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.RemoveMemberAsync(community.Id, user2.Id, user1.Id);

        // Assert
        result.Should().Be(CommunityMemberRemovalResult.Forbidden);
    }

    [Fact]
    public async Task RemoveMemberAsync_WhenRemovingCreator_ReturnsNotAllowed()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");

        // Act
        var result = await _communityService.RemoveMemberAsync(community.Id, creator.Id, creator.Id);

        // Assert
        result.Should().Be(CommunityMemberRemovalResult.NotAllowed);
    }

    [Fact]
    public async Task RemoveMemberAsync_WhenRemovingSelf_ReturnsNotAllowed()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        // Create community using service to ensure creator is added as admin
        var createRequest = new CreateCommunityRequest
        {
            Name = "Test Community",
            Description = "Test Description",
            IsPublic = true
        };
        var community = await _communityService.CreateAsync(createRequest, creator.Id);
        
        var membership = new CommunityMember
        {
            UserId = user.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Add(membership);
        await Context.SaveChangesAsync();

        // Make user an admin so they can try to remove themselves
        var userAdminMembership = new CommunityMember
        {
            UserId = user.Id,
            CommunityId = community.Id,
            Role = CommunityRole.Admin,
            JoinedAt = DateTime.UtcNow
        };
        Context.CommunityMembers.Remove(membership);
        Context.CommunityMembers.Add(userAdminMembership);
        await Context.SaveChangesAsync();

        // Act
        var result = await _communityService.RemoveMemberAsync(community.Id, user.Id, user.Id);

        // Assert
        result.Should().Be(CommunityMemberRemovalResult.NotAllowed);
    }

    [Fact]
    public async Task RemoveMemberAsync_WithNonExistentMember_ReturnsNotFound()
    {
        // Arrange
        var creator = await CreateTestUserAsync("creator@example.com", "Creator");
        var user = await CreateTestUserAsync("user@example.com", "User");
        var community = await CreateTestCommunityAsync(creator.Id, "Test Community", "test-community");

        // Act
        var result = await _communityService.RemoveMemberAsync(community.Id, user.Id, creator.Id);

        // Assert
        result.Should().Be(CommunityMemberRemovalResult.NotFound);
    }
}

