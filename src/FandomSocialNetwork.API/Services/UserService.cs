using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FandomSocialNetwork.API.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notificationService;
    private readonly IFileUploadService _fileUploadService;

    public UserService(
        ApplicationDbContext context, 
        UserManager<ApplicationUser> userManager, 
        INotificationService notificationService,
        IFileUploadService fileUploadService)
    {
        _context = context;
        _userManager = userManager;
        _notificationService = notificationService;
        _fileUploadService = fileUploadService;
    }

    public async Task<ApplicationUser?> GetByIdAsync(string id)
    {
        return await _userManager.FindByIdAsync(id);
    }

    public async Task<ApplicationUser?> GetByUsernameAsync(string username)
    {
        return await _userManager.FindByNameAsync(username);
    }

    public async Task<IEnumerable<ApplicationUser>> SearchAsync(string query, int page = 1, int pageSize = 20)
    {
        var users = await _userManager.Users
            .Where(u => u.IsActive && 
                (u.DisplayName.Contains(query) || 
                 u.UserName!.Contains(query) || 
                 u.Email!.Contains(query)))
            .OrderBy(u => u.DisplayName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return users;
    }

    public async Task<ApplicationUser?> UpdateProfileAsync(string userId, UpdateProfileRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        if (request.DisplayName != null)
            user.DisplayName = request.DisplayName;

        if (request.Bio != null)
            user.Bio = request.Bio;

        if (request.AvatarUrl != null)
            user.AvatarUrl = request.AvatarUrl;

        if (request.CoverImageUrl != null)
            user.CoverImageUrl = request.CoverImageUrl;

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return null;
        }

        return user;
    }

    public async Task<ApplicationUser?> UpdateProfileAsync(string userId, UpdateProfileFormRequest request)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return null;
        }

        if (request.DisplayName != null)
            user.DisplayName = request.DisplayName;

        if (request.Bio != null)
            user.Bio = request.Bio;

        // Handle avatar file upload
        if (request.AvatarFile != null)
        {
            var avatarResult = await _fileUploadService.UploadImageAsync(request.AvatarFile);
            if (avatarResult.Success)
            {
                // Delete old avatar if exists
                if (!string.IsNullOrEmpty(user.AvatarUrl))
                {
                    await _fileUploadService.DeleteFileAsync(user.AvatarUrl);
                }
                user.AvatarUrl = avatarResult.FileUrl;
            }
        }
        else if (request.AvatarUrl != null)
        {
            user.AvatarUrl = request.AvatarUrl;
        }

        // Handle cover image file upload
        if (request.CoverImageFile != null)
        {
            var coverResult = await _fileUploadService.UploadImageAsync(request.CoverImageFile);
            if (coverResult.Success)
            {
                // Delete old cover image if exists
                if (!string.IsNullOrEmpty(user.CoverImageUrl))
                {
                    await _fileUploadService.DeleteFileAsync(user.CoverImageUrl);
                }
                user.CoverImageUrl = coverResult.FileUrl;
            }
        }
        else if (request.CoverImageUrl != null)
        {
            user.CoverImageUrl = request.CoverImageUrl;
        }

        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return null;
        }

        return user;
    }

    public async Task<bool> FollowUserAsync(string followerId, string followedId)
    {
        if (followerId == followedId)
        {
            return false; // Cannot follow yourself
        }

        var existingFollow = await _context.Follows
            .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FollowedId == followedId);

        if (existingFollow != null)
        {
            return false; // Already following
        }

        var follow = new Follow
        {
            FollowerId = followerId,
            FollowedId = followedId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Follows.Add(follow);
        await _context.SaveChangesAsync();

        // Notify the followed user about new follower
        var follower = await _userManager.FindByIdAsync(followerId);
        if (follower != null)
        {
            await _notificationService.CreateAsync(new CreateNotificationRequest
            {
                UserId = followedId,
                Title = "New Follower",
                Message = $"{follower.DisplayName} started following you",
                Type = NotificationType.NewFollower,
                RelatedEntityId = follow.Id
            });
        }

        return true;
    }

    public async Task<bool> UnfollowUserAsync(string followerId, string followedId)
    {
        var follow = await _context.Follows
            .FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FollowedId == followedId);

        if (follow == null)
        {
            return false;
        }

        _context.Follows.Remove(follow);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> IsFollowingAsync(string followerId, string followedId)
    {
        return await _context.Follows
            .AnyAsync(f => f.FollowerId == followerId && f.FollowedId == followedId);
    }

    public async Task<IEnumerable<ApplicationUser>> GetFollowingAsync(string userId, int page = 1, int pageSize = 20)
    {
        var following = await _context.Follows
            .Where(f => f.FollowerId == userId)
            .Include(f => f.Followed)
            .OrderByDescending(f => f.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => f.Followed)
            .ToListAsync();

        return following;
    }

    public async Task<IEnumerable<ApplicationUser>> GetFollowersAsync(string userId, int page = 1, int pageSize = 20)
    {
        var followers = await _context.Follows
            .Where(f => f.FollowedId == userId)
            .Include(f => f.Follower)
            .OrderByDescending(f => f.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => f.Follower)
            .ToListAsync();

        return followers;
    }

    public async Task<UserStatistics> GetUserStatisticsAsync(string userId)
    {
        var postsCount = await _context.Posts
            .CountAsync(p => p.AuthorId == userId && p.IsActive);

        var commentsCount = await _context.Comments
            .CountAsync(c => c.AuthorId == userId && c.IsActive);

        var followersCount = await _context.Follows
            .CountAsync(f => f.FollowedId == userId);

        var followingCount = await _context.Follows
            .CountAsync(f => f.FollowerId == userId);

        var communitiesCount = await _context.CommunityMembers
            .CountAsync(cm => cm.UserId == userId);

        var likesReceivedCount = await _context.Likes
            .Include(l => l.Post)
            .Where(l => l.Post.AuthorId == userId)
            .CountAsync();

        return new UserStatistics
        {
            PostsCount = postsCount,
            CommentsCount = commentsCount,
            FollowersCount = followersCount,
            FollowingCount = followingCount,
            CommunitiesCount = communitiesCount,
            LikesReceivedCount = likesReceivedCount
        };
    }
}

