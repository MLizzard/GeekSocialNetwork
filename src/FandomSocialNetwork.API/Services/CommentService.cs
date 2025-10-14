using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using Microsoft.EntityFrameworkCore;

namespace FandomSocialNetwork.API.Services;

public class CommentService : ICommentService
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;

    public CommentService(ApplicationDbContext context, INotificationService notificationService)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public async Task<Comment?> GetByIdAsync(int id)
    {
        return await _context.Comments
            .Include(c => c.Author)
            .Include(c => c.Post)
            .Include(c => c.ParentComment)
            .Include(c => c.Replies)
            .FirstOrDefaultAsync(c => c.Id == id && c.IsActive);
    }

    public async Task<IEnumerable<Comment>> GetByPostAsync(int postId, int page = 1, int pageSize = 20)
    {
        return await _context.Comments
            .Where(c => c.PostId == postId && c.ParentCommentId == null && c.IsActive)
            .Include(c => c.Author)
            .Include(c => c.Replies)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Comment>> GetRepliesAsync(int parentCommentId, int page = 1, int pageSize = 20)
    {
        return await _context.Comments
            .Where(c => c.ParentCommentId == parentCommentId && c.IsActive)
            .Include(c => c.Author)
            .OrderBy(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<Comment> CreateAsync(CreateCommentRequest request, string authorId)
    {
        var comment = new Comment
        {
            Content = request.Content,
            AuthorId = authorId,
            PostId = request.PostId,
            ParentCommentId = request.ParentCommentId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Comments.Add(comment);
        await _context.SaveChangesAsync();

        // Load comment with author for notification
        comment = await _context.Comments
            .Include(c => c.Author)
            .FirstOrDefaultAsync(c => c.Id == comment.Id);

        // Load post with author for notification
        var post = await _context.Posts
            .Include(p => p.Author)
            .FirstOrDefaultAsync(p => p.Id == request.PostId);

        if (post != null && post.AuthorId != authorId && comment != null)
        {
            // Notify post author about new comment
            await _notificationService.CreateAsync(new CreateNotificationRequest
            {
                UserId = post.AuthorId,
                Title = "New Comment",
                Message = $"{comment.Author?.DisplayName ?? "Someone"} commented on your post",
                Type = NotificationType.NewComment,
                RelatedEntityId = comment.Id
            });
        }

        // If this is a reply to a comment, notify the parent comment author
        if (request.ParentCommentId.HasValue)
        {
            var parentComment = await _context.Comments
                .Include(c => c.Author)
                .FirstOrDefaultAsync(c => c.Id == request.ParentCommentId.Value);

            if (parentComment != null && parentComment.AuthorId != authorId)
            {
                await _notificationService.CreateAsync(new CreateNotificationRequest
                {
                    UserId = parentComment.AuthorId,
                    Title = "New Reply",
                    Message = $"{comment.Author?.DisplayName ?? "Someone"} replied to your comment",
                    Type = NotificationType.NewComment,
                    RelatedEntityId = comment.Id
                });
            }
        }

        return comment;
    }

    public async Task<Comment?> UpdateAsync(int id, UpdateCommentRequest request, string userId)
    {
        var comment = await _context.Comments
            .FirstOrDefaultAsync(c => c.Id == id && c.AuthorId == userId);

        if (comment == null)
        {
            return null;
        }

        comment.Content = request.Content;
        comment.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return comment;
    }

    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var comment = await _context.Comments
            .FirstOrDefaultAsync(c => c.Id == id && c.AuthorId == userId);

        if (comment == null)
        {
            return false;
        }

        comment.IsActive = false;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<int> GetCommentCountAsync(int postId)
    {
        return await _context.Comments
            .CountAsync(c => c.PostId == postId && c.IsActive);
    }
}

