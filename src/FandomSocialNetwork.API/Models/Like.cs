using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class Like
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Foreign Keys
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public int PostId { get; set; }

    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;
    public virtual Post Post { get; set; } = null!;
}

