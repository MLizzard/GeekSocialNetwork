using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using Microsoft.EntityFrameworkCore;

namespace FandomSocialNetwork.API.Services;

public class AuthService : IAuthService
{
	private readonly UserManager<ApplicationUser> _userManager;
	private readonly SignInManager<ApplicationUser> _signInManager;
	private readonly IConfiguration _configuration;
	private readonly ApplicationDbContext _context;

	public AuthService(
		UserManager<ApplicationUser> userManager,
		SignInManager<ApplicationUser> signInManager,
		IConfiguration configuration,
		ApplicationDbContext context)
	{
		_userManager = userManager;
		_signInManager = signInManager;
		_configuration = configuration;
		_context = context;
	}

	public async Task<AuthResult> RegisterAsync(RegisterRequest request)
	{
		var result = new AuthResult();

		var existingUser = await _userManager.FindByEmailAsync(request.Email);
		if (existingUser != null)
		{
			result.Errors.Add("User with this email already exists");
			return result;
		}

		var user = new ApplicationUser
		{
			UserName = request.Email,
			Email = request.Email,
			DisplayName = request.DisplayName,
			CreatedAt = DateTime.UtcNow
		};

		var createResult = await _userManager.CreateAsync(user, request.Password);
		if (!createResult.Succeeded)
		{
			result.Errors.AddRange(createResult.Errors.Select(e => e.Description));
			return result;
		}

		var jwtToken = await GenerateJwtTokenAsync(user);
		var refresh = await CreateAndStoreRefreshTokenAsync(user.Id);

		result.Success = true;
		result.Token = jwtToken;
		result.RefreshToken = refresh.Token;
		result.UserId = user.Id;
		result.DisplayName = user.DisplayName;
		result.Email = user.Email;
		result.AvatarUrl = user.AvatarUrl;
		result.CoverImageUrl = user.CoverImageUrl;
		return result;
	}

	public async Task<AuthResult> LoginAsync(LoginRequest request)
	{
		var result = new AuthResult();

		var user = await _userManager.FindByEmailAsync(request.Email);
		if (user == null)
		{
			result.Errors.Add("Invalid email or password");
			return result;
		}

		var signInResult = await _signInManager.CheckPasswordSignInAsync(user, request.Password, false);
		if (!signInResult.Succeeded)
		{
			result.Errors.Add("Invalid email or password");
			return result;
		}

		user.LastActiveAt = DateTime.UtcNow;
		await _userManager.UpdateAsync(user);

		var jwtToken = await GenerateJwtTokenAsync(user);
		var refresh = await CreateAndStoreRefreshTokenAsync(user.Id);

		result.Success = true;
		result.Token = jwtToken;
		result.RefreshToken = refresh.Token;
		result.UserId = user.Id;
		result.DisplayName = user.DisplayName;
		result.Email = user.Email;
		result.AvatarUrl = user.AvatarUrl;
		result.CoverImageUrl = user.CoverImageUrl;
		return result;
	}

	public async Task<AuthResult> RefreshTokenAsync(string refreshToken)
	{
		var result = new AuthResult();

		var existing = await _context.RefreshTokens
			.Include(rt => rt.User)
			.FirstOrDefaultAsync(rt => rt.Token == refreshToken);

		if (existing == null || !existing.IsActive)
		{
			result.Errors.Add("Invalid or expired refresh token");
			return result;
		}

		// rotate token
		existing.RevokedAt = DateTime.UtcNow;
		var newRefresh = await CreateAndStoreRefreshTokenAsync(existing.UserId);
		existing.ReplacedByToken = newRefresh.Token;
		await _context.SaveChangesAsync();

		var jwtToken = await GenerateJwtTokenAsync(existing.User);

		result.Success = true;
		result.Token = jwtToken;
		result.RefreshToken = newRefresh.Token;
		result.UserId = existing.User.Id;
		result.DisplayName = existing.User.DisplayName;
		result.Email = existing.User.Email;
		result.AvatarUrl = existing.User.AvatarUrl;
		result.CoverImageUrl = existing.User.CoverImageUrl;
		return result;
	}

	public async Task<bool> LogoutAsync(string userId)
	{
		var tokens = await _context.RefreshTokens
			.Where(rt => rt.UserId == userId && rt.RevokedAt == null && rt.ExpiresAt > DateTime.UtcNow)
			.ToListAsync();

		foreach (var t in tokens)
		{
			t.RevokedAt = DateTime.UtcNow;
		}

		await _context.SaveChangesAsync();
		return true;
	}

	public async Task<bool> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
	{
		var user = await _userManager.FindByIdAsync(userId);
		if (user == null)
		{
			return false;
		}

		var change = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
		if (!change.Succeeded)
		{
			return false;
		}

		// revoke all active refresh tokens after password change
		await LogoutAsync(userId);
		return true;
	}

	private async Task<string> GenerateJwtTokenAsync(ApplicationUser user)
	{
		var claims = new List<Claim>
		{
			new Claim(JwtRegisteredClaimNames.Sub, user.Id),
			new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
			new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
			new Claim(ClaimTypes.NameIdentifier, user.Id),
			new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
			new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
			new Claim(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
			new Claim("display_name", user.DisplayName),
			new Claim("avatar_url", user.AvatarUrl ?? string.Empty),
			new Claim("cover_image_url", user.CoverImageUrl ?? string.Empty)
		};

		var roles = await _userManager.GetRolesAsync(user);
		foreach (var role in roles)
		{
			claims.Add(new Claim(ClaimTypes.Role, role));
		}

		var keyString = _configuration.GetValue<string>("Jwt:Key");
		if (string.IsNullOrWhiteSpace(keyString))
		{
			throw new InvalidOperationException("JWT key is not configured");
		}
		var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(keyString));
		var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

		var issuer = _configuration.GetValue<string>("Jwt:Issuer");
		var audience = _configuration.GetValue<string>("Jwt:Audience");
		var expiryDays = _configuration.GetValue<int>("Jwt:ExpiryInDays");

		if (string.IsNullOrWhiteSpace(issuer))
		{
			throw new InvalidOperationException("JWT Issuer is not configured");
		}

		if (string.IsNullOrWhiteSpace(audience))
		{
			throw new InvalidOperationException("JWT Audience is not configured");
		}

		var token = new JwtSecurityToken(
			issuer: issuer,
			audience: audience,
			claims: claims,
			expires: DateTime.UtcNow.AddDays(expiryDays <= 0 ? 7 : expiryDays),
			signingCredentials: credentials
		);

		return new JwtSecurityTokenHandler().WriteToken(token);
	}

	private async Task<RefreshToken> CreateAndStoreRefreshTokenAsync(string userId)
	{
		var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
		var expiresDays = 30;
		var refresh = new RefreshToken
		{
			Token = token,
			UserId = userId,
			CreatedAt = DateTime.UtcNow,
			ExpiresAt = DateTime.UtcNow.AddDays(expiresDays)
		};
		_context.RefreshTokens.Add(refresh);
		await _context.SaveChangesAsync();
		return refresh;
	}
}

