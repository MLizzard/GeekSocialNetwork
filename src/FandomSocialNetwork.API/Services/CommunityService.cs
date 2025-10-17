using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using Microsoft.EntityFrameworkCore;

namespace FandomSocialNetwork.API.Services;

public class CommunityService : ICommunityService
{
    private readonly ApplicationDbContext _context;

    public CommunityService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Community?> GetByIdAsync(int id)
    {
        return await _context.Communities
            .Include(c => c.Creator)
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Id == id && c.IsActive);
    }

    public async Task<Community?> GetBySlugAsync(string slug)
    {
        return await _context.Communities
            .Include(c => c.Creator)
            .Include(c => c.Members)
            .FirstOrDefaultAsync(c => c.Slug == slug && c.IsActive);
    }

    public async Task<IEnumerable<Community>> GetAllAsync(int page = 1, int pageSize = 20)
    {
        return await _context.Communities
            .Where(c => c.IsActive)
            .Include(c => c.Creator)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Community>> SearchAsync(string query, int page = 1, int pageSize = 20)
    {
        return await _context.Communities
            .Where(c => c.IsActive && (c.Name.Contains(query) || c.Description!.Contains(query)))
            .Include(c => c.Creator)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<IEnumerable<Community>> SearchAsync(CommunitySearchFilter filter)
    {
        var query = _context.Communities
            .Where(c => c.IsActive)
            .Include(c => c.Creator)
            .Include(c => c.Members)
            .AsQueryable();

        // Apply filters
        if (!string.IsNullOrEmpty(filter.Query))
        {
            query = query.Where(c => 
                c.Name.Contains(filter.Query) || 
                c.Description!.Contains(filter.Query));
        }

        if (!string.IsNullOrEmpty(filter.CreatorId))
        {
            query = query.Where(c => c.CreatorId == filter.CreatorId);
        }

        if (filter.IsPublic.HasValue)
        {
            query = query.Where(c => c.IsPublic == filter.IsPublic.Value);
        }

        if (filter.FromDate.HasValue)
        {
            query = query.Where(c => c.CreatedAt >= filter.FromDate.Value);
        }

        if (filter.ToDate.HasValue)
        {
            query = query.Where(c => c.CreatedAt <= filter.ToDate.Value);
        }

        // Apply sorting
        var sortBy = filter.SortBy?.ToLower() ?? "date";
        var sortOrder = filter.SortOrder?.ToLower() ?? "desc";

        query = sortBy switch
        {
            "name" => sortOrder == "asc"
                ? query.OrderBy(c => c.Name)
                : query.OrderByDescending(c => c.Name),
            "members" => sortOrder == "asc"
                ? query.OrderBy(c => c.Members.Count)
                : query.OrderByDescending(c => c.Members.Count),
            _ => sortOrder == "asc"
                ? query.OrderBy(c => c.CreatedAt)
                : query.OrderByDescending(c => c.CreatedAt)
        };

        // Apply pagination
        return await query
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync();
    }

    public async Task<Community> CreateAsync(CreateCommunityRequest request, string creatorId)
    {
        var baseSlug = GenerateSlug(request.Name);
        var slug = baseSlug;
        var suffix = 1;
        while (await _context.Communities.AnyAsync(c => c.Slug == slug))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var community = new Community
        {
            Name = request.Name,
            Description = request.Description,
            AvatarUrl = request.AvatarUrl,
            CoverImageUrl = request.CoverImageUrl,
            Slug = slug,
            IsPublic = request.IsPublic,
            CreatorId = creatorId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Communities.Add(community);
        await _context.SaveChangesAsync();

        // Add creator as admin member
        var membership = new CommunityMember
        {
            UserId = creatorId,
            CommunityId = community.Id,
            Role = CommunityRole.Admin,
            JoinedAt = DateTime.UtcNow
        };

        _context.CommunityMembers.Add(membership);
        await _context.SaveChangesAsync();

        return community;
    }

    public async Task<Community?> UpdateAsync(int id, UpdateCommunityRequest request, string userId)
    {
        var community = await _context.Communities
            .FirstOrDefaultAsync(c => c.Id == id && c.CreatorId == userId);

        if (community == null)
        {
            return null;
        }

        if (request.Name != null)
        {
            community.Name = request.Name;
            var baseSlug = GenerateSlug(request.Name);
            var slug = baseSlug;
            var suffix = 1;
            while (await _context.Communities.AnyAsync(c => c.Slug == slug && c.Id != id))
            {
                slug = $"{baseSlug}-{suffix++}";
            }
            community.Slug = slug;
        }

        if (request.Description != null)
            community.Description = request.Description;

        if (request.AvatarUrl != null)
            community.AvatarUrl = request.AvatarUrl;

        if (request.CoverImageUrl != null)
            community.CoverImageUrl = request.CoverImageUrl;

        if (request.IsPublic.HasValue)
            community.IsPublic = request.IsPublic.Value;

        community.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return community;
    }

    public async Task<bool> DeleteAsync(int id, string userId)
    {
        var community = await _context.Communities
            .FirstOrDefaultAsync(c => c.Id == id && c.CreatorId == userId);

        if (community == null)
        {
            return false;
        }

        community.IsActive = false;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> JoinCommunityAsync(int communityId, string userId)
    {
        var existingMembership = await _context.CommunityMembers
            .FirstOrDefaultAsync(cm => cm.CommunityId == communityId && cm.UserId == userId);

        if (existingMembership != null)
        {
            return false; // Already a member
        }

        var membership = new CommunityMember
        {
            UserId = userId,
            CommunityId = communityId,
            Role = CommunityRole.Member,
            JoinedAt = DateTime.UtcNow
        };

        _context.CommunityMembers.Add(membership);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> LeaveCommunityAsync(int communityId, string userId)
    {
        var membership = await _context.CommunityMembers
            .FirstOrDefaultAsync(cm => cm.CommunityId == communityId && cm.UserId == userId);

        if (membership == null)
        {
            return false;
        }

        _context.CommunityMembers.Remove(membership);
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<IEnumerable<CommunityMember>> GetMembersAsync(int communityId, int page = 1, int pageSize = 20)
    {
        return await _context.CommunityMembers
            .Where(cm => cm.CommunityId == communityId)
            .Include(cm => cm.User)
            .OrderBy(cm => cm.JoinedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<bool> UpdateMemberRoleAsync(int communityId, string memberId, CommunityRole role, string adminId)
    {
        // Check if the admin has permission to update roles
        var adminMembership = await _context.CommunityMembers
            .FirstOrDefaultAsync(cm => cm.CommunityId == communityId && cm.UserId == adminId);

        if (adminMembership == null || adminMembership.Role != CommunityRole.Admin)
        {
            return false;
        }

        var membership = await _context.CommunityMembers
            .FirstOrDefaultAsync(cm => cm.CommunityId == communityId && cm.UserId == memberId);

        if (membership == null)
        {
            return false;
        }

        membership.Role = role;
        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<CommunityMemberRemovalResult> RemoveMemberAsync(int communityId, string memberId, string adminId)
    {
        var community = await _context.Communities
            .FirstOrDefaultAsync(c => c.Id == communityId);

        if (community == null)
        {
            return CommunityMemberRemovalResult.NotFound;
        }

        var adminMembership = await _context.CommunityMembers
            .FirstOrDefaultAsync(cm => cm.CommunityId == communityId && cm.UserId == adminId);

        var isCreator = community.CreatorId == adminId;
        if (!isCreator && (adminMembership == null || adminMembership.Role != CommunityRole.Admin))
        {
            return CommunityMemberRemovalResult.Forbidden;
        }

        if (community.CreatorId == memberId || memberId == adminId)
        {
            return CommunityMemberRemovalResult.NotAllowed;
        }

        var membership = await _context.CommunityMembers
            .FirstOrDefaultAsync(cm => cm.CommunityId == communityId && cm.UserId == memberId);

        if (membership == null)
        {
            return CommunityMemberRemovalResult.NotFound;
        }

        _context.CommunityMembers.Remove(membership);
        await _context.SaveChangesAsync();
        return CommunityMemberRemovalResult.Success;
    }

    private string GenerateSlug(string name)
    {
        return name.ToLowerInvariant()
            .Replace(" ", "-")
            .Replace("_", "-");
    }
}

