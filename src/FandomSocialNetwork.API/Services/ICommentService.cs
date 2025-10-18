using FandomSocialNetwork.API.Models;

namespace FandomSocialNetwork.API.Services;

public interface ICommentService
{
    Task<Comment?> GetByIdAsync(int id);
    Task<IEnumerable<Comment>> GetByPostAsync(int postId, int page = 1, int pageSize = 20);
    Task<IEnumerable<Comment>> GetRepliesAsync(int parentCommentId, int page = 1, int pageSize = 20);
    Task<Comment> CreateAsync(CreateCommentRequest request, string authorId);
    Task<Comment?> UpdateAsync(int id, UpdateCommentRequest request, string userId);
    Task<bool> DeleteAsync(int id, string userId);
    Task<int> GetCommentCountAsync(int postId);
    Task<bool> LikeAsync(int commentId, string userId);
    Task<bool> UnlikeAsync(int commentId, string userId);
    Task<bool> IsLikedAsync(int commentId, string userId);
    Task<int> GetLikeCountAsync(int commentId);
}

public class CreateCommentRequest
{
    public string Content { get; set; } = string.Empty;
    public int PostId { get; set; }
    public int? ParentCommentId { get; set; }
}

public class UpdateCommentRequest
{
    public string Content { get; set; } = string.Empty;
}

