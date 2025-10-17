using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Helpers;

namespace FandomSocialNetwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CommunitiesController : ControllerBase
{
    private readonly ICommunityService _communityService;

    public CommunitiesController(ICommunityService communityService)
    {
        _communityService = communityService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var communities = await _communityService.GetAllAsync(page, pageSize);
        return Ok(communities);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string query, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var communities = await _communityService.SearchAsync(query, page, pageSize);
        return Ok(communities);
    }

    [HttpGet("search/advanced")]
    public async Task<IActionResult> AdvancedSearch([FromQuery] CommunitySearchFilter filter)
    {
        var communities = await _communityService.SearchAsync(filter);
        return Ok(communities);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var community = await _communityService.GetByIdAsync(id);
        
        if (community == null)
        {
            return NotFound();
        }

        return Ok(community);
    }

    [HttpGet("slug/{slug}")]
    public async Task<IActionResult> GetBySlug(string slug)
    {
        var community = await _communityService.GetBySlugAsync(slug);
        
        if (community == null)
        {
            return NotFound();
        }

        return Ok(community);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create([FromBody] CreateCommunityRequest? request)
    {
        if (request == null)
        {
            return BadRequest("Request body is required");
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(new { 
                message = "Validation failed", 
                errors = ModelState 
            });
        }

        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "Name is required" });
        }

        try
        {
            var community = await _communityService.CreateAsync(request, userId);
            return CreatedAtAction(nameof(GetById), new { id = community.Id }, community);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCommunityRequest request)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var community = await _communityService.UpdateAsync(id, request, userId);
        
        if (community == null)
        {
            return NotFound();
        }

        return Ok(community);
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

        var result = await _communityService.DeleteAsync(id, userId);
        
        if (!result)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpPost("{id}/join")]
    [Authorize]
    public async Task<IActionResult> Join(int id)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _communityService.JoinCommunityAsync(id, userId);
        
        if (!result)
        {
            return BadRequest("Failed to join community");
        }

        return Ok("Successfully joined community");
    }

    [HttpPost("{id}/leave")]
    [Authorize]
    public async Task<IActionResult> Leave(int id)
    {
        var userId = User.GetUserId();
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _communityService.LeaveCommunityAsync(id, userId);
        
        if (!result)
        {
            return BadRequest("Failed to leave community");
        }

        return Ok("Successfully left community");
    }

    [HttpGet("{id}/members")]
    public async Task<IActionResult> GetMembers(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var members = await _communityService.GetMembersAsync(id, page, pageSize);
        return Ok(members);
    }

    [HttpPut("{id}/members/{memberId}/role")]
    [Authorize]
    public async Task<IActionResult> UpdateMemberRole(int id, string memberId, [FromBody] UpdateMemberRoleRequest request)
    {
        var adminId = User.GetUserId();
        if (string.IsNullOrEmpty(adminId))
        {
            return Unauthorized();
        }

        var ok = await _communityService.UpdateMemberRoleAsync(id, memberId, request.Role, adminId);
        if (!ok)
        {
            return Forbid();
        }

        return Ok();
    }

    [HttpDelete("{id}/members/{memberId}")]
    [Authorize]
    public async Task<IActionResult> RemoveMember(int id, string memberId)
    {
        var adminId = User.GetUserId();
        if (string.IsNullOrEmpty(adminId))
        {
            return Unauthorized();
        }

        var result = await _communityService.RemoveMemberAsync(id, memberId, adminId);

        return result switch
        {
            CommunityMemberRemovalResult.Success => NoContent(),
            CommunityMemberRemovalResult.NotFound => NotFound(),
            CommunityMemberRemovalResult.NotAllowed => BadRequest("Cannot remove this member"),
            CommunityMemberRemovalResult.Forbidden => Forbid(),
            _ => BadRequest()
        };
    }
}

public class UpdateMemberRoleRequest
{
    public CommunityRole Role { get; set; }
}

