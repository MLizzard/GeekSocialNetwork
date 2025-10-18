using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Helpers;

namespace FandomSocialNetwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id)
    {
        var user = await _userService.GetByIdAsync(id);
        
        if (user == null || !user.IsActive)
        {
            return NotFound();
        }

        return Ok(user);
    }

    [HttpGet("username/{username}")]
    public async Task<IActionResult> GetByUsername(string username)
    {
        var user = await _userService.GetByUsernameAsync(username);
        
        if (user == null || !user.IsActive)
        {
            return NotFound();
        }

        return Ok(user);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var user = await _userService.GetByIdAsync(userId);
        
        if (user == null)
        {
            return NotFound();
        }

        return Ok(new
        {
            user.Id,
            user.DisplayName,
            user.Email,
            user.Bio,
            user.AvatarUrl,
            user.CoverImageUrl,
            user.CreatedAt,
            user.LastActiveAt
        });
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string query, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var users = await _userService.SearchAsync(query, page, pageSize);
        return Ok(users);
    }

    [HttpPut("profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile([FromForm] UpdateProfileFormRequest request)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var user = await _userService.UpdateProfileAsync(userId, request);
        
        if (user == null)
        {
            return BadRequest("Failed to update profile");
        }

        return Ok(user);
    }

    [HttpPost("{id}/follow")]
    [Authorize]
    public async Task<IActionResult> Follow(string id)
    {
        var followerId = User.GetUserId();
        if (string.IsNullOrEmpty(followerId))
        {
            return Unauthorized();
        }

        var result = await _userService.FollowUserAsync(followerId, id);
        
        if (!result)
        {
            return BadRequest("Failed to follow user");
        }

        return Ok("Successfully followed user");
    }

    [HttpDelete("{id}/follow")]
    [Authorize]
    public async Task<IActionResult> Unfollow(string id)
    {
        var followerId = User.GetUserId();
        if (string.IsNullOrEmpty(followerId))
        {
            return Unauthorized();
        }

        var result = await _userService.UnfollowUserAsync(followerId, id);
        
        if (!result)
        {
            return BadRequest("Failed to unfollow user");
        }

        return Ok("Successfully unfollowed user");
    }

    [HttpGet("{id}/following")]
    public async Task<IActionResult> GetFollowing(string id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var following = await _userService.GetFollowingAsync(id, page, pageSize);
        return Ok(following);
    }

    [HttpGet("{id}/followers")]
    public async Task<IActionResult> GetFollowers(string id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var followers = await _userService.GetFollowersAsync(id, page, pageSize);
        return Ok(followers);
    }

    [HttpGet("{id}/statistics")]
    public async Task<IActionResult> GetStatistics(string id)
    {
        var statistics = await _userService.GetUserStatisticsAsync(id);
        return Ok(statistics);
    }

    [HttpGet("{id}/is-following")]
    [Authorize]
    public async Task<IActionResult> IsFollowing(string id)
    {
        var followerId = User.GetUserId();
        if (string.IsNullOrEmpty(followerId))
        {
            return Unauthorized();
        }

        var isFollowing = await _userService.IsFollowingAsync(followerId, id);
        return Ok(new { isFollowing });
    }
}

