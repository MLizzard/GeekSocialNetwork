using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using FandomSocialNetwork.API.Services;

namespace FandomSocialNetwork.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class FileUploadController : ControllerBase
{
    private readonly IFileUploadService _fileUploadService;
    private readonly ILogger<FileUploadController> _logger;

    public FileUploadController(IFileUploadService fileUploadService, ILogger<FileUploadController> logger)
    {
        _fileUploadService = fileUploadService;
        _logger = logger;
    }

    [HttpPost("image")]
    public async Task<IActionResult> UploadImage(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded");
        }

        var result = await _fileUploadService.UploadImageAsync(file);

        if (!result.Success)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(new
        {
            url = result.FileUrl,
            fileName = result.FileName,
            size = result.FileSize
        });
    }

    [HttpPost("video")]
    public async Task<IActionResult> UploadVideo(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest("No file uploaded");
        }

        var result = await _fileUploadService.UploadVideoAsync(file);

        if (!result.Success)
        {
            return BadRequest(result.ErrorMessage);
        }

        return Ok(new
        {
            url = result.FileUrl,
            fileName = result.FileName,
            size = result.FileSize
        });
    }

    [HttpDelete]
    public async Task<IActionResult> DeleteFile([FromQuery] string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            return BadRequest("File path is required");
        }

        var result = await _fileUploadService.DeleteFileAsync(filePath);

        if (!result)
        {
            return NotFound("File not found");
        }

        return Ok("File deleted successfully");
    }

    [HttpPost("multiple/images")]
    public async Task<IActionResult> UploadMultipleImages(List<IFormFile> files)
    {
        if (files == null || files.Count == 0)
        {
            return BadRequest("No files uploaded");
        }

        var results = new List<object>();
        var errors = new List<string>();

        foreach (var file in files)
        {
            var result = await _fileUploadService.UploadImageAsync(file);
            if (result.Success)
            {
                results.Add(new
                {
                    url = result.FileUrl,
                    fileName = result.FileName,
                    size = result.FileSize
                });
            }
            else
            {
                errors.Add($"{file.FileName}: {result.ErrorMessage}");
            }
        }

        return Ok(new
        {
            success = results,
            errors = errors
        });
    }
}

