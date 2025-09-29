using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class CommunityMember
{
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
    public CommunityRole Role { get; set; } = CommunityRole.Member;

    // Foreign Keys
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public int CommunityId { get; set; }

    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual Community Community { get; set; } = null!;
}

public enum CommunityRole
{
    Member,
    Moderator,
    Admin
}

