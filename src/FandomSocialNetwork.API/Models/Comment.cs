using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class Comment
{
    public int Id { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    // Foreign Keys
    [Required]
    public string AuthorId { get; set; } = string.Empty;

    [Required]
    public int PostId { get; set; }

    public int? ParentCommentId { get; set; }

    // Navigation properties
    public virtual ApplicationUser Author { get; set; } = null!;
    public virtual Post Post { get; set; } = null!;
    public virtual Comment? ParentComment { get; set; }
    public virtual ICollection<Comment> Replies { get; set; } = new List<Comment>();
    public virtual ICollection<CommentLike> Likes { get; set; } = new List<CommentLike>();
}

