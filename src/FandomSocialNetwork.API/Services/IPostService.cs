using FandomSocialNetwork.API.Models;

namespace FandomSocialNetwork.API.Services;

public interface IPostService
{
    Task<Post?> GetByIdAsync(int id);
    Task<IEnumerable<Post>> GetByCommunityAsync(int communityId, int page = 1, int pageSize = 20);
    Task<IEnumerable<Post>> GetByUserAsync(string userId, int page = 1, int pageSize = 20);
    Task<IEnumerable<Post>> GetFeedAsync(string userId, int page = 1, int pageSize = 20);
    Task<IEnumerable<Post>> SearchAsync(PostSearchFilter filter);
    Task<Post> CreateAsync(CreatePostRequest request, string authorId);
    Task<Post> CreateAsync(CreatePostFormRequest request, string authorId);
    Task<Post?> UpdateAsync(int id, UpdatePostRequest request, string userId);
    Task<Post?> UpdateAsync(int id, UpdatePostFormRequest request, string userId);
    Task<bool> DeleteAsync(int id, string userId);
    Task<bool> LikePostAsync(int postId, string userId);
    Task<bool> UnlikePostAsync(int postId, string userId);
    Task<bool> IsLikedByUserAsync(int postId, string userId);
    Task<int> GetLikeCountAsync(int postId);
}

public class PostSearchFilter
{
    public string? Query { get; set; }
    public int? CommunityId { get; set; }
    public string? AuthorId { get; set; }
    public PostType? Type { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public string? SortBy { get; set; } // "date", "likes", "comments"
    public string? SortOrder { get; set; } // "asc", "desc"
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class CreatePostRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public PostType Type { get; set; } = PostType.Text;
    public int CommunityId { get; set; }
}

public class CreatePostFormRequest
{
    public string Title { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public IFormFile? ImageFile { get; set; }
    public IFormFile? VideoFile { get; set; }
    public PostType Type { get; set; } = PostType.Text;
    public int CommunityId { get; set; }
}

public class UpdatePostRequest
{
    public string? Title { get; set; }
    public string? Content { get; set; }
    public string? ImageUrl { get; set; }
    public PostType? Type { get; set; }
}

public class UpdatePostFormRequest
{
    public string? Title { get; set; }
    public string? Content { get; set; }
    public IFormFile? ImageFile { get; set; }
    public IFormFile? VideoFile { get; set; }
    public PostType? Type { get; set; }
}

