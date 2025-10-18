using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Helpers;

namespace FandomSocialNetwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommentsController : ControllerBase
{
    private readonly ICommentService _commentService;

    public CommentsController(ICommentService commentService)
    {
        _commentService = commentService;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var comment = await _commentService.GetByIdAsync(id);
        
        if (comment == null)
        {
            return NotFound();
        }

        return Ok(comment);
    }

    [HttpGet("post/{postId}")]
    public async Task<IActionResult> GetByPost(int postId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var comments = await _commentService.GetByPostAsync(postId, page, pageSize);
        return Ok(comments);
    }

    [HttpGet("replies/{parentCommentId}")]
    public async Task<IActionResult> GetReplies(int parentCommentId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var replies = await _commentService.GetRepliesAsync(parentCommentId, page, pageSize);
        return Ok(replies);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreateCommentRequest request)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var comment = await _commentService.CreateAsync(request, userId);
        return CreatedAtAction(nameof(GetById), new { id = comment.Id }, comment);
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCommentRequest request)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var comment = await _commentService.UpdateAsync(id, request, userId);
        
        if (comment == null)
        {
            return NotFound();
        }

        return Ok(comment);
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

        var result = await _commentService.DeleteAsync(id, userId);
        
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpGet("post/{postId}/count")]
    public async Task<IActionResult> GetCommentCount(int postId)
    {
        var count = await _commentService.GetCommentCountAsync(postId);
        return Ok(new { count });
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

        var result = await _commentService.LikeAsync(id, userId);

        if (!result)
        {
            return BadRequest("Failed to like comment");
        }

        return Ok("Comment liked successfully");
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

        var result = await _commentService.UnlikeAsync(id, userId);

        if (!result)
        {
            return BadRequest("Failed to unlike comment");
        }

        return Ok("Comment unliked successfully");
    }

    [HttpGet("{id}/likes")]
    public async Task<IActionResult> GetLikeCount(int id)
    {
        var count = await _commentService.GetLikeCountAsync(id);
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

        var isLiked = await _commentService.IsLikedAsync(id, userId);
        return Ok(new { isLiked });
    }
}

