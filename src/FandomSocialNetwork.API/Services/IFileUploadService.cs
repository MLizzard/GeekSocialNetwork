namespace FandomSocialNetwork.API.Services;

public interface IFileUploadService
{
    Task<FileUploadResult> UploadImageAsync(IFormFile file);
    Task<FileUploadResult> UploadVideoAsync(IFormFile file);
    Task<bool> DeleteFileAsync(string filePath);
    Task<bool> FileExistsAsync(string filePath);
}

public class FileUploadResult
{
    public bool Success { get; set; }
    public string? FileUrl { get; set; }
    public string? FileName { get; set; }
    public long FileSize { get; set; }
    public string? ErrorMessage { get; set; }
}

