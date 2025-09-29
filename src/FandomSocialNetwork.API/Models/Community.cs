using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class Community
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    [MaxLength(200)]
    public string? AvatarUrl { get; set; }

    [MaxLength(200)]
    public string? CoverImageUrl { get; set; }

    [Required]
    [MaxLength(50)]
    public string Slug { get; set; } = string.Empty;

    public bool IsPublic { get; set; } = true;
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Foreign Keys
    [Required]
    public string CreatorId { get; set; } = string.Empty;

    // Navigation properties
    public virtual ApplicationUser Creator { get; set; } = null!;
    public virtual ICollection<Post> Posts { get; set; } = new List<Post>();
    public virtual ICollection<CommunityMember> Members { get; set; } = new List<CommunityMember>();
}

