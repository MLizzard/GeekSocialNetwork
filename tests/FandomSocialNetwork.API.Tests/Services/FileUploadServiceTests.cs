using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using FandomSocialNetwork.API.Services;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Services;

public class FileUploadServiceTests : IDisposable
{
    private readonly FileUploadService _fileUploadService;
    private readonly Mock<IWebHostEnvironment> _environmentMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<ILogger<FileUploadService>> _loggerMock;
    private readonly string _tempDirectory;

    public FileUploadServiceTests()
    {
        _tempDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDirectory);

        _environmentMock = new Mock<IWebHostEnvironment>();
        _environmentMock.Setup(e => e.ContentRootPath).Returns(_tempDirectory);
        _environmentMock.Setup(e => e.WebRootPath).Returns((string?)null!);

        _configurationMock = new Mock<IConfiguration>();
        _configurationMock.Setup(c => c["BaseUrl"]).Returns("https://test.example.com");
        _configurationMock.Setup(c => c["UploadsPath"]).Returns("uploads");

        _loggerMock = new Mock<ILogger<FileUploadService>>();

        _fileUploadService = new FileUploadService(
            _environmentMock.Object,
            _configurationMock.Object,
            _loggerMock.Object);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDirectory))
        {
            Directory.Delete(_tempDirectory, true);
        }
    }

    private IFormFile CreateMockFormFile(string fileName, string content, long length)
    {
        var fileMock = new Mock<IFormFile>();
        var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
        
        fileMock.Setup(f => f.FileName).Returns(fileName);
        fileMock.Setup(f => f.Length).Returns(length);
        fileMock.Setup(f => f.OpenReadStream()).Returns(stream);
        fileMock.Setup(f => f.CopyToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Returns((Stream target, CancellationToken ct) =>
            {
                stream.Position = 0;
                return stream.CopyToAsync(target, ct);
            });

        return fileMock.Object;
    }

    [Fact]
    public async Task UploadImageAsync_WithValidImage_ReturnsSuccess()
    {
        // Arrange
        var file = CreateMockFormFile("test.jpg", "fake image content", 1024);

        // Act
        var result = await _fileUploadService.UploadImageAsync(file);

        // Assert
        result.Success.Should().BeTrue();
        result.FileUrl.Should().NotBeNullOrEmpty();
        result.FileUrl.Should().StartWith("https://test.example.com/uploads/images/");
        result.FileName.Should().NotBeNullOrEmpty();
        result.FileName.Should().Contain("test.jpg");
        result.FileSize.Should().Be(1024);
        result.ErrorMessage.Should().BeNull();

        // Verify file was created
        var files = Directory.GetFiles(Path.Combine(_tempDirectory, "uploads", "images"));
        files.Should().HaveCount(1);
        files[0].Should().Contain("test.jpg");
    }

    [Fact]
    public async Task UploadImageAsync_WithEmptyFile_ReturnsError()
    {
        // Arrange
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("test.jpg");
        fileMock.Setup(f => f.Length).Returns(0);

        // Act
        var result = await _fileUploadService.UploadImageAsync(fileMock.Object);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("File is empty");
        result.FileUrl.Should().BeNull();
    }


    [Fact]
    public async Task UploadImageAsync_WithFileTooLarge_ReturnsError()
    {
        // Arrange
        var file = CreateMockFormFile("test.jpg", "content", 11 * 1024 * 1024); // 11 MB

        // Act
        var result = await _fileUploadService.UploadImageAsync(file);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("exceeds maximum allowed size");
    }

    [Fact]
    public async Task UploadImageAsync_WithInvalidExtension_ReturnsError()
    {
        // Arrange
        var file = CreateMockFormFile("test.txt", "content", 1024);

        // Act
        var result = await _fileUploadService.UploadImageAsync(file);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("File type not allowed");
    }

    [Theory]
    [InlineData(".jpg")]
    [InlineData(".jpeg")]
    [InlineData(".png")]
    [InlineData(".gif")]
    [InlineData(".webp")]
    public async Task UploadImageAsync_WithAllowedExtensions_ReturnsSuccess(string extension)
    {
        // Arrange
        var file = CreateMockFormFile($"test{extension}", "content", 1024);

        // Act
        var result = await _fileUploadService.UploadImageAsync(file);

        // Assert
        result.Success.Should().BeTrue();
        result.FileName.Should().Contain(extension);
    }

    [Fact]
    public async Task UploadVideoAsync_WithValidVideo_ReturnsSuccess()
    {
        // Arrange
        var file = CreateMockFormFile("test.mp4", "fake video content", 1024 * 1024);

        // Act
        var result = await _fileUploadService.UploadVideoAsync(file);

        // Assert
        result.Success.Should().BeTrue();
        result.FileUrl.Should().NotBeNullOrEmpty();
        result.FileUrl.Should().StartWith("https://test.example.com/uploads/videos/");
        result.FileName.Should().NotBeNullOrEmpty();
        result.FileName.Should().Contain("test.mp4");
        result.FileSize.Should().Be(1024 * 1024);
        result.ErrorMessage.Should().BeNull();

        // Verify file was created
        var files = Directory.GetFiles(Path.Combine(_tempDirectory, "uploads", "videos"));
        files.Should().HaveCount(1);
        files[0].Should().Contain("test.mp4");
    }

    [Fact]
    public async Task UploadVideoAsync_WithEmptyFile_ReturnsError()
    {
        // Arrange
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns("test.mp4");
        fileMock.Setup(f => f.Length).Returns(0);

        // Act
        var result = await _fileUploadService.UploadVideoAsync(fileMock.Object);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Be("File is empty");
    }

    [Fact]
    public async Task UploadVideoAsync_WithFileTooLarge_ReturnsError()
    {
        // Arrange
        var file = CreateMockFormFile("test.mp4", "content", 101 * 1024 * 1024); // 101 MB

        // Act
        var result = await _fileUploadService.UploadVideoAsync(file);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("exceeds maximum allowed size");
    }

    [Fact]
    public async Task UploadVideoAsync_WithInvalidExtension_ReturnsError()
    {
        // Arrange
        var file = CreateMockFormFile("test.txt", "content", 1024);

        // Act
        var result = await _fileUploadService.UploadVideoAsync(file);

        // Assert
        result.Success.Should().BeFalse();
        result.ErrorMessage.Should().Contain("File type not allowed");
    }

    [Theory]
    [InlineData(".mp4")]
    [InlineData(".webm")]
    [InlineData(".mov")]
    [InlineData(".avi")]
    public async Task UploadVideoAsync_WithAllowedExtensions_ReturnsSuccess(string extension)
    {
        // Arrange
        var file = CreateMockFormFile($"test{extension}", "content", 1024 * 1024);

        // Act
        var result = await _fileUploadService.UploadVideoAsync(file);

        // Assert
        result.Success.Should().BeTrue();
        result.FileName.Should().Contain(extension);
    }

    [Fact]
    public async Task DeleteFileAsync_WithExistingFile_ReturnsTrue()
    {
        // Arrange
        var testFile = Path.Combine(_tempDirectory, "test.txt");
        await File.WriteAllTextAsync(testFile, "test content");

        // Act
        var result = await _fileUploadService.DeleteFileAsync(testFile);

        // Assert
        result.Should().BeTrue();
        File.Exists(testFile).Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_WithNonExistentFile_ReturnsFalse()
    {
        // Arrange
        var nonExistentFile = Path.Combine(_tempDirectory, "nonexistent.txt");

        // Act
        var result = await _fileUploadService.DeleteFileAsync(nonExistentFile);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_WithEmptyPath_ReturnsFalse()
    {
        // Act
        var result = await _fileUploadService.DeleteFileAsync(string.Empty);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_WithNullPath_ReturnsFalse()
    {
        // Act
        var result = await _fileUploadService.DeleteFileAsync(null!);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteFileAsync_WithUrlPath_ExtractsPathAndDeletes()
    {
        // Arrange
        var relativePath = "uploads/images/test.jpg";
        var fullPath = Path.Combine(_tempDirectory, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllTextAsync(fullPath, "test content");
        var url = $"https://test.example.com/{relativePath}";

        // Act
        var result = await _fileUploadService.DeleteFileAsync(url);

        // Assert
        result.Should().BeTrue();
        File.Exists(fullPath).Should().BeFalse();
    }

    [Fact]
    public async Task FileExistsAsync_WithExistingFile_ReturnsTrue()
    {
        // Arrange
        var testFile = Path.Combine(_tempDirectory, "test.txt");
        await File.WriteAllTextAsync(testFile, "test content");

        // Act
        var result = await _fileUploadService.FileExistsAsync(testFile);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task FileExistsAsync_WithNonExistentFile_ReturnsFalse()
    {
        // Arrange
        var nonExistentFile = Path.Combine(_tempDirectory, "nonexistent.txt");

        // Act
        var result = await _fileUploadService.FileExistsAsync(nonExistentFile);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task FileExistsAsync_WithEmptyPath_ReturnsFalse()
    {
        // Act
        var result = await _fileUploadService.FileExistsAsync(string.Empty);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task FileExistsAsync_WithNullPath_ReturnsFalse()
    {
        // Act
        var result = await _fileUploadService.FileExistsAsync(null!);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task FileExistsAsync_WithUrlPath_ExtractsPathAndChecks()
    {
        // Arrange
        var relativePath = "uploads/images/test.jpg";
        var fullPath = Path.Combine(_tempDirectory, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        await File.WriteAllTextAsync(fullPath, "test content");
        var url = $"https://test.example.com/{relativePath}";

        // Act
        var result = await _fileUploadService.FileExistsAsync(url);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task UploadImageAsync_GeneratesUniqueFileName()
    {
        // Arrange
        var file1 = CreateMockFormFile("test.jpg", "content1", 1024);
        var file2 = CreateMockFormFile("test.jpg", "content2", 1024);

        // Act
        var result1 = await _fileUploadService.UploadImageAsync(file1);
        var result2 = await _fileUploadService.UploadImageAsync(file2);

        // Assert
        result1.Success.Should().BeTrue();
        result2.Success.Should().BeTrue();
        result1.FileName.Should().NotBe(result2.FileName);
    }
}

