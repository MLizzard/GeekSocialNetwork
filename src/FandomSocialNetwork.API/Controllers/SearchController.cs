using Microsoft.AspNetCore.Mvc;
using FandomSocialNetwork.API.Services;

namespace FandomSocialNetwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly IPostService _postService;
    private readonly ICommunityService _communityService;
    private readonly IUserService _userService;

    public SearchController(
        IPostService postService,
        ICommunityService communityService,
        IUserService userService)
    {
        _postService = postService;
        _communityService = communityService;
        _userService = userService;
    }

    [HttpGet("posts")]
    public async Task<IActionResult> SearchPosts([FromQuery] PostSearchFilter filter)
    {
        var posts = await _postService.SearchAsync(filter);
        return Ok(posts);
    }

    [HttpGet("communities")]
    public async Task<IActionResult> SearchCommunities([FromQuery] CommunitySearchFilter filter)
    {
        var communities = await _communityService.SearchAsync(filter);
        return Ok(communities);
    }

    [HttpGet("users")]
    public async Task<IActionResult> SearchUsers([FromQuery] string query, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var users = await _userService.SearchAsync(query, page, pageSize);
        return Ok(users);
    }

    [HttpGet("all")]
    public async Task<IActionResult> SearchAll([FromQuery] string query, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        var postFilter = new PostSearchFilter
        {
            Query = query,
            Page = page,
            PageSize = pageSize
        };

        var communityFilter = new CommunitySearchFilter
        {
            Query = query,
            Page = page,
            PageSize = pageSize
        };

        var posts = await _postService.SearchAsync(postFilter);
        var communities = await _communityService.SearchAsync(communityFilter);
        var users = await _userService.SearchAsync(query, page, pageSize);

        return Ok(new
        {
            posts = posts,
            communities = communities,
            users = users
        });
    }
}

