using FandomSocialNetwork.API.Models;

namespace FandomSocialNetwork.API.Services;

public interface ICommunityService
{
    Task<Community?> GetByIdAsync(int id);
    Task<Community?> GetBySlugAsync(string slug);
    Task<IEnumerable<Community>> GetAllAsync(int page = 1, int pageSize = 20);
    Task<IEnumerable<Community>> SearchAsync(string query, int page = 1, int pageSize = 20);
    Task<IEnumerable<Community>> SearchAsync(CommunitySearchFilter filter);
    Task<Community> CreateAsync(CreateCommunityRequest request, string creatorId);
    Task<Community?> UpdateAsync(int id, UpdateCommunityRequest request, string userId);
    Task<bool> DeleteAsync(int id, string userId);
    Task<bool> JoinCommunityAsync(int communityId, string userId);
    Task<bool> LeaveCommunityAsync(int communityId, string userId);
    Task<IEnumerable<CommunityMember>> GetMembersAsync(int communityId, int page = 1, int pageSize = 20);
    Task<bool> UpdateMemberRoleAsync(int communityId, string memberId, CommunityRole role, string adminId);
}

public class CommunitySearchFilter
{
    public string? Query { get; set; }
    public string? CreatorId { get; set; }
    public bool? IsPublic { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? SortBy { get; set; } // "date", "name", "members"
    public string? SortOrder { get; set; } // "asc", "desc"
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class CreateCommunityRequest
{
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string? Description { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("avatarUrl")]
    public string? AvatarUrl { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("coverImageUrl")]
    public string? CoverImageUrl { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("isPublic")]
    public bool IsPublic { get; set; } = true;
}

public class UpdateCommunityRequest
{
    [System.Text.Json.Serialization.JsonPropertyName("name")]
    public string? Name { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("description")]
    public string? Description { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("avatarUrl")]
    public string? AvatarUrl { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("coverImageUrl")]
    public string? CoverImageUrl { get; set; }
    
    [System.Text.Json.Serialization.JsonPropertyName("isPublic")]
    public bool? IsPublic { get; set; }
}

