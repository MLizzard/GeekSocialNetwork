using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class Follow
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Keys
    [Required]
    public string FollowerId { get; set; } = string.Empty;

    [Required]
    public string FollowedId { get; set; } = string.Empty;

    // Navigation properties
    public virtual ApplicationUser Follower { get; set; } = null!;
    public virtual ApplicationUser Followed { get; set; } = null!;
}

