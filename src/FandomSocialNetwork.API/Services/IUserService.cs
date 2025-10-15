using FandomSocialNetwork.API.Models;

namespace FandomSocialNetwork.API.Services;

public interface IUserService
{
    Task<ApplicationUser?> GetByIdAsync(string id);
    Task<ApplicationUser?> GetByUsernameAsync(string username);
    Task<IEnumerable<ApplicationUser>> SearchAsync(string query, int page = 1, int pageSize = 20);
    Task<ApplicationUser?> UpdateProfileAsync(string userId, UpdateProfileRequest request);
    Task<ApplicationUser?> UpdateProfileAsync(string userId, UpdateProfileFormRequest request);
    Task<bool> FollowUserAsync(string followerId, string followedId);
    Task<bool> UnfollowUserAsync(string followerId, string followedId);
    Task<bool> IsFollowingAsync(string followerId, string followedId);
    Task<IEnumerable<ApplicationUser>> GetFollowingAsync(string userId, int page = 1, int pageSize = 20);
    Task<IEnumerable<ApplicationUser>> GetFollowersAsync(string userId, int page = 1, int pageSize = 20);
    Task<UserStatistics> GetUserStatisticsAsync(string userId);
}

public class UpdateProfileRequest
{
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public string? AvatarUrl { get; set; }
    public string? CoverImageUrl { get; set; }
}

public class UpdateProfileFormRequest
{
    public string? DisplayName { get; set; }
    public string? Bio { get; set; }
    public IFormFile? AvatarFile { get; set; }
    public IFormFile? CoverImageFile { get; set; }
    public string? AvatarUrl { get; set; } // Для сохранения существующего URL
    public string? CoverImageUrl { get; set; } // Для сохранения существующего URL
}

public class UserStatistics
{
    public int PostsCount { get; set; }
    public int CommentsCount { get; set; }
    public int FollowersCount { get; set; }
    public int FollowingCount { get; set; }
    public int CommunitiesCount { get; set; }
    public int LikesReceivedCount { get; set; }
}

