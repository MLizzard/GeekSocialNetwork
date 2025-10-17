using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using Microsoft.EntityFrameworkCore;

namespace FandomSocialNetwork.API.Services;

public class PostService : IPostService
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IFileUploadService _fileUploadService;

    public PostService(ApplicationDbContext context, INotificationService notificationService, IFileUploadService fileUploadService)
    {
        _context = context;
        _notificationService = notificationService;
        _fileUploadService = fileUploadService;
    }

    public async Task<Post?> GetByIdAsync(int id)
    {
        return await _context.Posts
            .Include(p => p.Author)
            .Include(p => p.Community)
            .Include(p => p.Likes)
            .Include(p => p.Comments)
            .FirstOrDefaultAsync(p => p.Id == id && p.IsActive);
    }

    public async Task<IEnumerable<Post>> GetByCommunityAsync(int communityId, int page = 1, int pageSize = 20)
    {
        return await _context.Posts
            .Where(p => p.CommunityId == communityId && p.IsActive)
            .Include(p => p.Author)
            .Include(p => p.Likes)
            .Include(p => p.Comments)
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Post>> GetByUserAsync(string userId, int page = 1, int pageSize = 20)
    {
        return await _context.Posts
            .Where(p => p.AuthorId == userId && p.IsActive)
            .Include(p => p.Author)
            .Include(p => p.Community)
            .Include(p => p.Likes)
            .Include(p => p.Comments)
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Post>> GetFeedAsync(string userId, int page = 1, int pageSize = 20)
    {
        // Get communities the user is a member of
        var userCommunities = await _context.CommunityMembers
            .Where(cm => cm.UserId == userId)
            .Select(cm => cm.CommunityId)
            .ToListAsync();

        return await _context.Posts
            .Where(p => userCommunities.Contains(p.CommunityId) && p.IsActive)
            .Include(p => p.Author)
            .Include(p => p.Community)
            .Include(p => p.Likes)
            .Include(p => p.Comments)
            .OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<Post> CreateAsync(CreatePostRequest request, string authorId)
    {
        // Check if user is a member of the community or the creator
        var community = await _context.Communities
            .FirstOrDefaultAsync(c => c.Id == request.CommunityId);
        
        if (community == null)
        {
            throw new UnauthorizedAccessException("Community not found");
        }

        var isMember = await _context.CommunityMembers
            .AnyAsync(cm => cm.CommunityId == request.CommunityId && cm.UserId == authorId);
        
        var isCreator = community.CreatorId == authorId;

        if (!isMember && !isCreator)
        {
            throw new UnauthorizedAccessException("User must be a member of the community to create posts");
        }

        var post = new Post
        {
            Title = request.Title,
            Content = request.Content,
            ImageUrl = request.ImageUrl,
            Type = request.Type,
            AuthorId = authorId,
            CommunityId = request.CommunityId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Posts.Add(post);
        await _context.SaveChangesAsync();
        return post;
    }

    public async Task<Post> CreateAsync(CreatePostFormRequest request, string authorId)
    {
        // Check if user is a member of the community or the creator
        var community = await _context.Communities
            .FirstOrDefaultAsync(c => c.Id == request.CommunityId);
        
        if (community == null)
        {
            throw new UnauthorizedAccessException("Community not found");
        }

        var isMember = await _context.CommunityMembers
            .AnyAsync(cm => cm.CommunityId == request.CommunityId && cm.UserId == authorId);
        
        var isCreator = community.CreatorId == authorId;

        if (!isMember && !isCreator)
        {
            throw new UnauthorizedAccessException("User must be a member of the community to create posts");
        }

        string? imageUrl = null;

        // Handle image file upload
        if (request.ImageFile != null)
        {
            var imageResult = await _fileUploadService.UploadImageAsync(request.ImageFile);
            if (imageResult.Success)
            {
                imageUrl = imageResult.FileUrl;
                request.Type = PostType.Image;
            }
        }

        // Handle video file upload
        if (request.VideoFile != null)
        {
            var videoResult = await _fileUploadService.UploadVideoAsync(request.VideoFile);
            if (videoResult.Success)
            {
                imageUrl = videoResult.FileUrl; // Using ImageUrl field for video URL
                request.Type = PostType.Video;
            }
        }

        var post = new Post
        {
            Title = request.Title,
            Content = request.Content,
            ImageUrl = imageUrl,
            Type = request.Type,
            AuthorId = authorId,
            CommunityId = request.CommunityId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Posts.Add(post);
        await _context.SaveChangesAsync();
        return post;
    }

    public async Task<Post?> UpdateAsync(int id, UpdatePostRequest request, string userId)
    {
        var post = await _context.Posts
            .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == userId);

        if (post == null)
        {
            return null;
        }

        if (request.Title != null)
            post.Title = request.Title;

        if (request.Content != null)
            post.Content = request.Content;

        if (request.ImageUrl != null)
            post.ImageUrl = request.ImageUrl;

        if (request.Type.HasValue)
            post.Type = request.Type.Value;

        post.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return post;
    }

    public async Task<Post?> UpdateAsync(int id, UpdatePostFormRequest request, string userId)
    {
        var post = await _context.Posts
            .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == userId);

        if (post == null)
        {
            return null;
        }

        if (request.Title != null)
            post.Title = request.Title;

        if (request.Content != null)
            post.Content = request.Content;

        // Handle image file upload
        if (request.ImageFile != null)
        {
            var imageResult = await _fileUploadService.UploadImageAsync(request.ImageFile);
            if (imageResult.Success)
            {
                // Delete old image if exists
                if (!string.IsNullOrEmpty(post.ImageUrl))
                {
                    await _fileUploadService.DeleteFileAsync(post.ImageUrl);
                }
                post.ImageUrl = imageResult.FileUrl;
                post.Type = PostType.Image;
            }
        }

        // Handle video file upload
        if (request.VideoFile != null)
        {
            var videoResult = await _fileUploadService.UploadVideoAsync(request.VideoFile);
            if (videoResult.Success)
            {
                // Delete old video if exists
                if (!string.IsNullOrEmpty(post.ImageUrl))
                {
                    await _fileUploadService.DeleteFileAsync(post.ImageUrl);
                }
                post.ImageUrl = videoResult.FileUrl;
                post.Type = PostType.Video;
            }
        }

        if (request.Type.HasValue)
            post.Type = request.Type.Value;

        post.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return post;
    }

    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var post = await _context.Posts
            .Include(p => p.Community)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (post == null || !post.IsActive)
        {
            return false;
        }

        // Check if user is the author
        if (post.AuthorId == userId)
        {
            post.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }

        // Check if user is admin or moderator of the community
        var membership = await _context.CommunityMembers
            .FirstOrDefaultAsync(cm => cm.CommunityId == post.CommunityId && cm.UserId == userId);

        if (membership != null && (membership.Role == CommunityRole.Admin || membership.Role == CommunityRole.Moderator))
        {
            post.IsActive = false;
            await _context.SaveChangesAsync();
            return true;
        }

        return false;
    }

    public async Task<bool> LikePostAsync(int postId, string userId)
    {
        var existingLike = await _context.Likes
            .FirstOrDefaultAsync(l => l.PostId == postId && l.UserId == userId);

        if (existingLike != null)
        {
            return false; // Already liked
        }

        var like = new Like
        {
            UserId = userId,
            PostId = postId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Likes.Add(like);
        await _context.SaveChangesAsync();

        // Notify post author about new like
        var post = await _context.Posts
            .Include(p => p.Author)
            .FirstOrDefaultAsync(p => p.Id == postId);

        if (post != null && post.AuthorId != userId)
        {
            var liker = await _context.Users.FindAsync(userId);
            if (liker != null)
            {
                await _notificationService.CreateAsync(new CreateNotificationRequest
                {
                    UserId = post.AuthorId,
                    Title = "New Like",
                    Message = $"{liker.DisplayName} liked your post",
                    Type = NotificationType.NewLike,
                    RelatedEntityId = postId
                });
            }
        }

        return true;
    }

    public async Task<bool> UnlikePostAsync(int postId, string userId)
    {
        var like = await _context.Likes
            .FirstOrDefaultAsync(l => l.PostId == postId && l.UserId == userId);

        if (like == null)
        {
            return false;
        }

        _context.Likes.Remove(like);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IsLikedByUserAsync(int postId, string userId)
    {
        return await _context.Likes
            .AnyAsync(l => l.PostId == postId && l.UserId == userId);
    }

    public async Task<int> GetLikeCountAsync(int postId)
    {
        return await _context.Likes
            .CountAsync(l => l.PostId == postId);
    }

    public async Task<IEnumerable<Post>> SearchAsync(PostSearchFilter filter)
    {
        var query = _context.Posts
            .Where(p => p.IsActive)
            .Include(p => p.Author)
            .Include(p => p.Community)
            .Include(p => p.Likes)
            .Include(p => p.Comments)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(filter.Query))
        {
            query = query.Where(p => 
                p.Title.Contains(filter.Query) || 
                p.Content.Contains(filter.Query));
        }

        if (filter.CommunityId.HasValue)
        {
            query = query.Where(p => p.CommunityId == filter.CommunityId.Value);
        }

        if (!string.IsNullOrEmpty(filter.AuthorId))
        {
            query = query.Where(p => p.AuthorId == filter.AuthorId);
        }

        if (filter.Type.HasValue)
        {
            query = query.Where(p => p.Type == filter.Type.Value);
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(p => p.CreatedAt >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(p => p.CreatedAt <= filter.ToDate.Value);
        }

        // Apply sorting
        var sortBy = filter.SortBy?.ToLower() ?? "date";
        var sortOrder = filter.SortOrder?.ToLower() ?? "desc";

        query = sortBy switch
        {
            "likes" => sortOrder == "asc" 
                ? query.OrderBy(p => p.Likes.Count)
                : query.OrderByDescending(p => p.Likes.Count),
            "comments" => sortOrder == "asc"
                ? query.OrderBy(p => p.Comments.Count(c => c.IsActive))
                : query.OrderByDescending(p => p.Comments.Count(c => c.IsActive)),
            _ => sortOrder == "asc"
                ? query.OrderBy(p => p.CreatedAt)
                : query.OrderByDescending(p => p.CreatedAt)
        };

        // Apply pagination
        return await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();
    }
}

