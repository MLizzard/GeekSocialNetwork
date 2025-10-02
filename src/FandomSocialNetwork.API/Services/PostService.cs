using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using Microsoft.EntityFrameworkCore;

namespace FandomSocialNetwork.API.Services;

public class PostService : IPostService
{
    private readonly ApplicationDbContext _context;

    public PostService(ApplicationDbContext context)
    {
        _context = context;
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

    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var post = await _context.Posts
            .FirstOrDefaultAsync(p => p.Id == id && p.AuthorId == userId);

        if (post == null)
        {
            return false;
        }

        post.IsActive = false;
        await _context.SaveChangesAsync();
        return true;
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
}

