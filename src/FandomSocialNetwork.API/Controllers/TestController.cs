using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using FandomSocialNetwork.API.Helpers;

namespace FandomSocialNetwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    [HttpGet("test-auth")]
    [Authorize]
    public IActionResult TestAuth()
    {
        var userId = User.GetUserId();
        var sub = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
        var email = User.GetEmail();
        var name = User.FindFirst(ClaimTypes.Name)?.Value;
        var displayName = User.GetDisplayName();

        return Ok(new
        {
            message = "Authentication successful!",
            userId = userId,
            sub = sub,
            email = email,
            name = name,
            displayName = displayName,
            allClaims = User.Claims.Select(c => new { c.Type, c.Value }).ToList()
        });
    }

    [HttpGet("test-no-auth")]
    public IActionResult TestNoAuth()
    {
        return Ok(new { message = "This endpoint doesn't require authentication" });
    }
}

