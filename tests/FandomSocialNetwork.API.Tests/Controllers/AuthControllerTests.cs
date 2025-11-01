using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FandomSocialNetwork.API.Controllers;
using FandomSocialNetwork.API.Services;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Controllers;

public class AuthControllerTests
{
    private readonly AuthController _controller;
    private readonly Mock<IAuthService> _authServiceMock;

    public AuthControllerTests()
    {
        _authServiceMock = new Mock<IAuthService>();
        _controller = new AuthController(_authServiceMock.Object);
    }

    [Fact]
    public async Task Register_WithValidRequest_ReturnsOk()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "test@example.com",
            Password = "Password123!",
            DisplayName = "Test User"
        };

        var authResult = new AuthResult
        {
            Success = true,
            Token = "test-token",
            RefreshToken = "test-refresh-token",
            UserId = "user-id"
        };

        _authServiceMock.Setup(s => s.RegisterAsync(It.IsAny<RegisterRequest>()))
            .ReturnsAsync(authResult);

        // Act
        var result = await _controller.Register(request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(authResult);
        _authServiceMock.Verify(s => s.RegisterAsync(request), Times.Once);
    }

    [Fact]
    public async Task Register_WithInvalidRequest_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "test@example.com",
            Password = "Password123!",
            DisplayName = "Test User"
        };

        var authResult = new AuthResult
        {
            Success = false,
            Errors = new List<string> { "Email already exists" }
        };

        _authServiceMock.Setup(s => s.RegisterAsync(It.IsAny<RegisterRequest>()))
            .ReturnsAsync(authResult);

        // Act
        var result = await _controller.Register(request);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.Value.Should().BeEquivalentTo(authResult);
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsOk()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "test@example.com",
            Password = "Password123!"
        };

        var authResult = new AuthResult
        {
            Success = true,
            Token = "test-token",
            RefreshToken = "test-refresh-token",
            UserId = "user-id"
        };

        _authServiceMock.Setup(s => s.LoginAsync(It.IsAny<LoginRequest>()))
            .ReturnsAsync(authResult);

        // Act
        var result = await _controller.Login(request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(authResult);
        _authServiceMock.Verify(s => s.LoginAsync(request), Times.Once);
    }

    [Fact]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "test@example.com",
            Password = "WrongPassword"
        };

        var authResult = new AuthResult
        {
            Success = false,
            Errors = new List<string> { "Invalid credentials" }
        };

        _authServiceMock.Setup(s => s.LoginAsync(It.IsAny<LoginRequest>()))
            .ReturnsAsync(authResult);

        // Act
        var result = await _controller.Login(request);

        // Assert
        result.Should().BeOfType<UnauthorizedObjectResult>();
        var unauthorizedResult = result as UnauthorizedObjectResult;
        unauthorizedResult!.Value.Should().BeEquivalentTo(authResult);
    }

    [Fact]
    public async Task RefreshToken_WithValidToken_ReturnsOk()
    {
        // Arrange
        var request = new RefreshTokenRequest
        {
            RefreshToken = "valid-refresh-token"
        };

        var authResult = new AuthResult
        {
            Success = true,
            Token = "new-token",
            RefreshToken = "new-refresh-token",
            UserId = "user-id"
        };

        _authServiceMock.Setup(s => s.RefreshTokenAsync(It.IsAny<string>()))
            .ReturnsAsync(authResult);

        // Act
        var result = await _controller.RefreshToken(request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(authResult);
        _authServiceMock.Verify(s => s.RefreshTokenAsync(request.RefreshToken), Times.Once);
    }

    [Fact]
    public async Task RefreshToken_WithInvalidToken_ReturnsUnauthorized()
    {
        // Arrange
        var request = new RefreshTokenRequest
        {
            RefreshToken = "invalid-refresh-token"
        };

        var authResult = new AuthResult
        {
            Success = false,
            Errors = new List<string> { "Invalid refresh token" }
        };

        _authServiceMock.Setup(s => s.RefreshTokenAsync(It.IsAny<string>()))
            .ReturnsAsync(authResult);

        // Act
        var result = await _controller.RefreshToken(request);

        // Assert
        result.Should().BeOfType<UnauthorizedObjectResult>();
        var unauthorizedResult = result as UnauthorizedObjectResult;
        unauthorizedResult!.Value.Should().BeEquivalentTo(authResult);
    }

    [Fact]
    public async Task Logout_WithValidUserId_ReturnsOk()
    {
        // Arrange
        var request = new LogoutRequest
        {
            UserId = "user-id"
        };

        _authServiceMock.Setup(s => s.LogoutAsync(It.IsAny<string>()))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Logout(request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Logged out successfully");
        _authServiceMock.Verify(s => s.LogoutAsync(request.UserId), Times.Once);
    }

    [Fact]
    public async Task Logout_WithInvalidUserId_ReturnsBadRequest()
    {
        // Arrange
        var request = new LogoutRequest
        {
            UserId = "invalid-user-id"
        };

        _authServiceMock.Setup(s => s.LogoutAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.Logout(request);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.Value.Should().Be("Logout failed");
    }

    [Fact]
    public async Task ChangePassword_WithValidData_ReturnsOk()
    {
        // Arrange
        var request = new ChangePasswordRequest
        {
            UserId = "user-id",
            CurrentPassword = "OldPassword123!",
            NewPassword = "NewPassword123!"
        };

        _authServiceMock.Setup(s => s.ChangePasswordAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>()))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.ChangePassword(request);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Password changed successfully");
        _authServiceMock.Verify(s => s.ChangePasswordAsync(
            request.UserId,
            request.CurrentPassword,
            request.NewPassword), Times.Once);
    }

    [Fact]
    public async Task ChangePassword_WithInvalidData_ReturnsBadRequest()
    {
        // Arrange
        var request = new ChangePasswordRequest
        {
            UserId = "user-id",
            CurrentPassword = "WrongPassword",
            NewPassword = "NewPassword123!"
        };

        _authServiceMock.Setup(s => s.ChangePasswordAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<string>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.ChangePassword(request);

        // Assert
        result.Should().BeOfType<BadRequestObjectResult>();
        var badRequestResult = result as BadRequestObjectResult;
        badRequestResult!.Value.Should().Be("Password change failed");
    }
}

