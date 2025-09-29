using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class Notification
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Message { get; set; } = string.Empty;

    public NotificationType Type { get; set; }
    public bool IsRead { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Keys
    [Required]
    public string UserId { get; set; } = string.Empty;

    public int? RelatedEntityId { get; set; } // ID of related post, comment, etc.

    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;
}

public enum NotificationType
{
    NewPost,
    NewComment,
    NewLike,
    NewFollower,
    CommunityInvite,
    SystemMessage
}

