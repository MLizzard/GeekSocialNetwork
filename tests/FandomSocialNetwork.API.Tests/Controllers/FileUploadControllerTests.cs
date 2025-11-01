using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FandomSocialNetwork.API.Controllers;
using FandomSocialNetwork.API.Services;
using Microsoft.Extensions.Logging;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Controllers;

public class FileUploadControllerTests : ControllerTestBase
{
    private readonly FileUploadController _controller;
    private readonly Mock<IFileUploadService> _fileUploadServiceMock;
    private readonly Mock<ILogger<FileUploadController>> _loggerMock;

    public FileUploadControllerTests()
    {
        _fileUploadServiceMock = new Mock<IFileUploadService>();
        _loggerMock = new Mock<ILogger<FileUploadController>>();
        _controller = new FileUploadController(_fileUploadServiceMock.Object, _loggerMock.Object);
    }

    private IFormFile CreateMockFormFile(string fileName, long length)
    {
        var fileMock = new Mock<IFormFile>();
        fileMock.Setup(f => f.FileName).Returns(fileName);
        fileMock.Setup(f => f.Length).Returns(length);
        return fileMock.Object;
    }

    [Fact]
    public async Task UploadImage_WithValidFile_ReturnsOk()
    {
        // Arrange
        var file = CreateMockFormFile("test.jpg", 1024);
        var uploadResult = new FileUploadResult
        {
            Success = true,
            FileUrl = "https://example.com/uploads/test.jpg",
            FileName = "test.jpg",
            FileSize = 1024
        };

        _fileUploadServiceMock.Setup(s => s.UploadImageAsync(file))
            .ReturnsAsync(uploadResult);

        // Act
        var result = await _controller.UploadImage(file);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().NotBeNull();
    }

    [Fact]
    public async Task UploadImage_WithNullFile_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.UploadImage(null!);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.Value.Should().Be("No file uploaded");
    }

    [Fact]
    public async Task UploadVideo_WithValidFile_ReturnsOk()
    {
        // Arrange
        var file = CreateMockFormFile("test.mp4", 1024 * 1024);
        var uploadResult = new FileUploadResult
        {
            Success = true,
            FileUrl = "https://example.com/uploads/test.mp4",
            FileName = "test.mp4",
            FileSize = 1024 * 1024
        };

        _fileUploadServiceMock.Setup(s => s.UploadVideoAsync(file))
            .ReturnsAsync(uploadResult);

        // Act
        var result = await _controller.UploadVideo(file);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }

    [Fact]
    public async Task DeleteFile_WithValidPath_ReturnsOk()
    {
        // Arrange
        var filePath = "uploads/test.jpg";
        _fileUploadServiceMock.Setup(s => s.DeleteFileAsync(filePath))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.DeleteFile(filePath);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("File deleted successfully");
    }

    [Fact]
    public async Task DeleteFile_WithEmptyPath_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.DeleteFile(string.Empty);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.Value.Should().Be("File path is required");
    }
}

