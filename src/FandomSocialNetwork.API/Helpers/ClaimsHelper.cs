using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace FandomSocialNetwork.API.Helpers;

public static class ClaimsHelper
{
    public static string? GetUserId(this ClaimsPrincipal user)
    {
        // Try multiple claim types for compatibility
        return user.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? user.FindFirst("sub")?.Value
            ?? user.FindFirst(ClaimTypes.Name)?.Value;
    }

    public static string? GetEmail(this ClaimsPrincipal user)
    {
        return user.FindFirst(JwtRegisteredClaimNames.Email)?.Value
            ?? user.FindFirst(ClaimTypes.Email)?.Value;
    }

    public static string? GetDisplayName(this ClaimsPrincipal user)
    {
        return user.FindFirst("display_name")?.Value
            ?? user.FindFirst(ClaimTypes.Name)?.Value;
    }

    public static string? GetAvatarUrl(this ClaimsPrincipal user)
    {
        return user.FindFirst("avatar_url")?.Value;
    }

    public static string? GetCoverImageUrl(this ClaimsPrincipal user)
    {
        return user.FindFirst("cover_image_url")?.Value;
    }
}

