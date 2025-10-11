using System.ComponentModel.DataAnnotations;

namespace FandomSocialNetwork.API.Models;

public class RefreshToken
{
	public int Id { get; set; }

	[Required]
	[MaxLength(256)]
	public string Token { get; set; } = string.Empty;

	[Required]
	public string UserId { get; set; } = string.Empty;

	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	public DateTime ExpiresAt { get; set; }
	public DateTime? RevokedAt { get; set; }
	[MaxLength(256)]
	public string? ReplacedByToken { get; set; }

	public bool IsActive => RevokedAt == null && DateTime.UtcNow < ExpiresAt;

	public virtual ApplicationUser User { get; set; } = null!;
}
