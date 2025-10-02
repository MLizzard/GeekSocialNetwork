using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;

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

        // Check if user already exists
        var existingUser = await _userManager.FindByEmailAsync(request.Email);
        if (existingUser != null)
        {
            result.Errors.Add("User with this email already exists");
            return result;
        }

        // Create new user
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

        // Generate tokens
        var token = await GenerateJwtTokenAsync(user);
        var refreshToken = GenerateRefreshToken();

        // Store refresh token (in a real app, you'd store this in a database)
        // For now, we'll just return it

        result.Success = true;
        result.Token = token;
        result.RefreshToken = refreshToken;
        result.UserId = user.Id;
        result.DisplayName = user.DisplayName;
        result.Email = user.Email;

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

        // Update last active
        user.LastActiveAt = DateTime.UtcNow;
        await _userManager.UpdateAsync(user);

        // Generate tokens
        var token = await GenerateJwtTokenAsync(user);
        var refreshToken = GenerateRefreshToken();

        result.Success = true;
        result.Token = token;
        result.RefreshToken = refreshToken;
        result.UserId = user.Id;
        result.DisplayName = user.DisplayName;
        result.Email = user.Email;

        return result;
    }

    public async Task<AuthResult> RefreshTokenAsync(string refreshToken)
    {
        var result = new AuthResult();

        // In a real app, you'd validate the refresh token against the database
        // For now, we'll just return an error
        result.Errors.Add("Refresh token validation not implemented");
        return result;
    }

    public async Task<bool> LogoutAsync(string userId)
    {
        // In a real app, you'd invalidate the refresh token
        // For now, we'll just return true
        return true;
    }

    public async Task<bool> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return false;
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        return result.Succeeded;
    }

    private async Task<string> GenerateJwtTokenAsync(ApplicationUser user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.UserName ?? ""),
            new Claim(ClaimTypes.Email, user.Email ?? ""),
            new Claim("sub", user.Id),
            new Claim("display_name", user.DisplayName)
        };

        var roles = await _userManager.GetRolesAsync(user);
        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddDays(int.Parse(_configuration["Jwt:ExpiryInDays"]!)),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string GenerateRefreshToken()
    {
        // In a real app, you'd generate a secure random token
        return Guid.NewGuid().ToString();
    }
}

