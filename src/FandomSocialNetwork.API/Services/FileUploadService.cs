using System.IO;

namespace FandomSocialNetwork.API.Services;

public class FileUploadService : IFileUploadService
{
    private readonly IWebHostEnvironment _environment;
    private readonly IConfiguration _configuration;
    private readonly ILogger<FileUploadService> _logger;

    private const long MaxImageSize = 10 * 1024 * 1024; // 10 MB
    private const long MaxVideoSize = 100 * 1024 * 1024; // 100 MB
    private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private static readonly string[] AllowedVideoExtensions = { ".mp4", ".webm", ".mov", ".avi" };

    public FileUploadService(
        IWebHostEnvironment environment,
        IConfiguration configuration,
        ILogger<FileUploadService> logger)
    {
        _environment = environment;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<FileUploadResult> UploadImageAsync(IFormFile file)
    {
        var result = new FileUploadResult { FileSize = file.Length };

        // Validate file
        var validationResult = ValidateImageFile(file);
        if (!validationResult.Success)
        {
            result.ErrorMessage = validationResult.ErrorMessage;
            return result;
        }

        try
        {
            var fileName = GenerateUniqueFileName(file.FileName);
            var uploadsFolder = GetUploadsFolder("images");
            var filePath = Path.Combine(uploadsFolder, fileName);

            // Ensure directory exists
            Directory.CreateDirectory(uploadsFolder);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Generate URL
            var baseUrl = _configuration["BaseUrl"] ?? "https://localhost:60054";
            var relativePath = $"uploads/images/{fileName}";
            var fileUrl = $"{baseUrl}/{relativePath}";

            result.Success = true;
            result.FileUrl = fileUrl;
            result.FileName = fileName;

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading image file");
            result.ErrorMessage = "Failed to upload file";
            return result;
        }
    }

    public async Task<FileUploadResult> UploadVideoAsync(IFormFile file)
    {
        var result = new FileUploadResult { FileSize = file.Length };

        // Validate file
        var validationResult = ValidateVideoFile(file);
        if (!validationResult.Success)
        {
            result.ErrorMessage = validationResult.ErrorMessage;
            return result;
        }

        try
        {
            var fileName = GenerateUniqueFileName(file.FileName);
            var uploadsFolder = GetUploadsFolder("videos");
            var filePath = Path.Combine(uploadsFolder, fileName);

            // Ensure directory exists
            Directory.CreateDirectory(uploadsFolder);

            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            // Generate URL
            var baseUrl = _configuration["BaseUrl"] ?? "https://localhost:60054";
            var relativePath = $"uploads/videos/{fileName}";
            var fileUrl = $"{baseUrl}/{relativePath}";

            result.Success = true;
            result.FileUrl = fileUrl;
            result.FileName = fileName;

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading video file");
            result.ErrorMessage = "Failed to upload file";
            return result;
        }
    }

    public async Task<bool> DeleteFileAsync(string filePath)
    {
        try
        {
            if (string.IsNullOrEmpty(filePath))
                return false;

            // Extract relative path from URL if needed
            var relativePath = filePath;
            if (filePath.StartsWith("http"))
            {
                var uri = new Uri(filePath);
                relativePath = uri.AbsolutePath.TrimStart('/');
            }

            var fullPath = Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, relativePath);

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                return await Task.FromResult(true);
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file: {FilePath}", filePath);
            return false;
        }
    }

    public async Task<bool> FileExistsAsync(string filePath)
    {
        try
        {
            if (string.IsNullOrEmpty(filePath))
                return false;

            var relativePath = filePath;
            if (filePath.StartsWith("http"))
            {
                var uri = new Uri(filePath);
                relativePath = uri.AbsolutePath.TrimStart('/');
            }

            var fullPath = Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, relativePath);
            return await Task.FromResult(File.Exists(fullPath));
        }
        catch
        {
            return false;
        }
    }

    private (bool Success, string? ErrorMessage) ValidateImageFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return (false, "File is empty");
        }

        if (file.Length > MaxImageSize)
        {
            return (false, $"File size exceeds maximum allowed size of {MaxImageSize / (1024 * 1024)} MB");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedImageExtensions.Contains(extension))
        {
            return (false, $"File type not allowed. Allowed types: {string.Join(", ", AllowedImageExtensions)}");
        }

        return (true, null);
    }

    private (bool Success, string? ErrorMessage) ValidateVideoFile(IFormFile file)
    {
        if (file == null || file.Length == 0)
        {
            return (false, "File is empty");
        }

        if (file.Length > MaxVideoSize)
        {
            return (false, $"File size exceeds maximum allowed size of {MaxVideoSize / (1024 * 1024)} MB");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedVideoExtensions.Contains(extension))
        {
            return (false, $"File type not allowed. Allowed types: {string.Join(", ", AllowedVideoExtensions)}");
        }

        return (true, null);
    }

    private string GenerateUniqueFileName(string originalFileName)
    {
        var extension = Path.GetExtension(originalFileName);
        var fileName = Path.GetFileNameWithoutExtension(originalFileName);
        var uniqueFileName = $"{Guid.NewGuid()}_{fileName}{extension}";
        return uniqueFileName;
    }

    private string GetUploadsFolder(string subfolder)
    {
        var uploadsPath = _configuration["UploadsPath"] ?? "uploads";
        var fullPath = Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, uploadsPath, subfolder);
        return fullPath;
    }
}

