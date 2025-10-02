using FandomSocialNetwork.API.Models;

namespace FandomSocialNetwork.API.Services;

public interface ICommunityService
{
    Task<Community?> GetByIdAsync(int id);
    Task<Community?> GetBySlugAsync(string slug);
    Task<IEnumerable<Community>> GetAllAsync(int page = 1, int pageSize = 20);
    Task<IEnumerable<Community>> SearchAsync(string query, int page = 1, int pageSize = 20);
    Task<Community> CreateAsync(CreateCommunityRequest request, string creatorId);
    Task<Community?> UpdateAsync(int id, UpdateCommunityRequest request, string userId);
    Task<bool> DeleteAsync(int id, string userId);
    Task<bool> JoinCommunityAsync(int communityId, string userId);
    Task<bool> LeaveCommunityAsync(int communityId, string userId);
    Task<IEnumerable<CommunityMember>> GetMembersAsync(int communityId, int page = 1, int pageSize = 20);
    Task<bool> UpdateMemberRoleAsync(int communityId, string memberId, CommunityRole role, string adminId);
}

public class CreateCommunityRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? AvatarUrl { get; set; }
    public string? CoverImageUrl { get; set; }
    public bool IsPublic { get; set; } = true;
}

public class UpdateCommunityRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? AvatarUrl { get; set; }
    public string? CoverImageUrl { get; set; }
    public bool? IsPublic { get; set; }
}

