using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class CommentLike
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Keys
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public int CommentId { get; set; }

    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual Comment Comment { get; set; } = null!;
}

