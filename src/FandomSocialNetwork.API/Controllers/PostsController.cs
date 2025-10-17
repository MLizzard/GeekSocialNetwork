using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Helpers;

namespace FandomSocialNetwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PostsController : ControllerBase
{
    private readonly IPostService _postService;

    public PostsController(IPostService postService)
    {
        _postService = postService;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var post = await _postService.GetByIdAsync(id);
        
        if (post == null)
        {
            return NotFound();
        }

        return Ok(post);
    }

    [HttpGet("community/{communityId}")]
    public async Task<IActionResult> GetByCommunity(int communityId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var posts = await _postService.GetByCommunityAsync(communityId, page, pageSize);
        return Ok(posts);
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetByUser(string userId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var posts = await _postService.GetByUserAsync(userId, page, pageSize);
        return Ok(posts);
    }

    [HttpGet("feed")]
    [Authorize]
    public async Task<IActionResult> GetFeed([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var posts = await _postService.GetFeedAsync(userId, page, pageSize);
        return Ok(posts);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreatePostRequest request)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var post = await _postService.CreateAsync(request, userId);
        return CreatedAtAction(nameof(GetById), new { id = post.Id }, post);
    }

    [HttpPost("with-file")]
    [Authorize]
    public async Task<IActionResult> CreateWithFile([FromForm] CreatePostFormRequest request)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var post = await _postService.CreateAsync(request, userId);
        return CreatedAtAction(nameof(GetById), new { id = post.Id }, post);
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> Update(int id, [FromForm] UpdatePostFormRequest request)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var post = await _postService.UpdateAsync(id, request, userId);
        
        if (post == null)
        {
            return NotFound();
        }

        return Ok(post);
    }

    [HttpDelete("{id}")]
    [Authorize]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _postService.DeleteAsync(id, userId);
        
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpPost("{id}/like")]
    [Authorize]
    public async Task<IActionResult> Like(int id)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _postService.LikePostAsync(id, userId);
        
        if (!result)
        {
            return BadRequest("Failed to like post");
        }

        return Ok("Post liked successfully");
    }

    [HttpDelete("{id}/like")]
    [Authorize]
    public async Task<IActionResult> Unlike(int id)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _postService.UnlikePostAsync(id, userId);
        
        if (!result)
        {
            return BadRequest("Failed to unlike post");
        }

        return Ok("Post unliked successfully");
    }

    [HttpGet("{id}/likes")]
    public async Task<IActionResult> GetLikeCount(int id)
    {
        var count = await _postService.GetLikeCountAsync(id);
        return Ok(new { count });
    }

    [HttpGet("{id}/is-liked")]
    [Authorize]
    public async Task<IActionResult> IsLiked(int id)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var isLiked = await _postService.IsLikedByUserAsync(id, userId);
        return Ok(new { isLiked });
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] PostSearchFilter filter)
    {
        var posts = await _postService.SearchAsync(filter);
        return Ok(posts);
    }
}

