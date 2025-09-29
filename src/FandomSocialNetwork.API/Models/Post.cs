using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class Post
{
    public int Id { get; set; }

    [Required]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [Required]
    public string Content { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? ImageUrl { get; set; }

    public PostType Type { get; set; } = PostType.Text;
    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Foreign Keys
    [Required]
    public string AuthorId { get; set; } = string.Empty;

    [Required]
    public int CommunityId { get; set; }

    // Navigation properties
    public virtual ApplicationUser Author { get; set; } = null!;
    public virtual Community Community { get; set; } = null!;
    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public virtual ICollection<Like> Likes { get; set; } = new List<Like>();
}

public enum PostType
{
    Text,
    Image,
    Video,
    Link
}

