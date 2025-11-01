using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Moq;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Tests.Helpers;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Services;

public class AuthServiceTests : TestBase
{
    private readonly AuthService _authService;

    public AuthServiceTests()
    {
        // Setup UserManager to work with InMemory database
        UserManagerMock.Setup(um => um.FindByEmailAsync(It.IsAny<string>()))
            .Returns<string>(email =>
            {
                var user = Context.Users.FirstOrDefault(u => u.Email == email);
                return Task.FromResult(user);
            });

        UserManagerMock.Setup(um => um.FindByIdAsync(It.IsAny<string>()))
            .Returns<string>(id =>
            {
                var user = Context.Users.Find(id);
                return Task.FromResult(user);
            });

        UserManagerMock.Setup(um => um.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .Returns<ApplicationUser, string>((user, password) =>
            {
                Context.Users.Add(user);
                Context.SaveChanges();
                return Task.FromResult(IdentityResult.Success);
            });

        UserManagerMock.Setup(um => um.UpdateAsync(It.IsAny<ApplicationUser>()))
            .Returns<ApplicationUser>(user =>
            {
                Context.Users.Update(user);
                Context.SaveChanges();
                return Task.FromResult(IdentityResult.Success);
            });

        UserManagerMock.Setup(um => um.ChangePasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns<ApplicationUser, string, string>((user, currentPassword, newPassword) =>
            {
                // Simple validation - in real scenario this would check password hash
                return Task.FromResult(IdentityResult.Success);
            });

        UserManagerMock.Setup(um => um.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .Returns<ApplicationUser>(user => Task.FromResult<IList<string>>(new List<string>()));

        // Setup SignInManager
        SignInManagerMock.Setup(sm => sm.CheckPasswordSignInAsync(
                It.IsAny<ApplicationUser>(),
                It.IsAny<string>(),
                It.IsAny<bool>()))
            .Returns<ApplicationUser, string, bool>((user, password, lockoutOnFailure) =>
            {
                // Simple validation - in real scenario this would check password hash
                if (user != null && password == "ValidPassword123!")
                {
                    return Task.FromResult(SignInResult.Success);
                }
                return Task.FromResult(SignInResult.Failed);
            });

        _authService = new AuthService(
            UserManagerMock.Object,
            SignInManagerMock.Object,
            Configuration,
            Context);
    }

    [Fact]
    public async Task RegisterAsync_WithValidData_ReturnsSuccess()
    {
        // Arrange
        var request = new RegisterRequest
        {
            Email = "newuser@example.com",
            Password = "Password123!",
            DisplayName = "New User"
        };

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.Token.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.UserId.Should().NotBeNullOrEmpty();
        result.Email.Should().Be(request.Email);
        result.DisplayName.Should().Be(request.DisplayName);
        result.Errors.Should().BeEmpty();

        // Verify user was created
        var user = Context.Users.FirstOrDefault(u => u.Email == request.Email);
        user.Should().NotBeNull();
        user!.Email.Should().Be(request.Email);
        user.DisplayName.Should().Be(request.DisplayName);
    }

    [Fact]
    public async Task RegisterAsync_WithExistingEmail_ReturnsError()
    {
        // Arrange
        var existingUser = await CreateTestUserAsync("existing@example.com");
        var request = new RegisterRequest
        {
            Email = "existing@example.com",
            Password = "Password123!",
            DisplayName = "New User"
        };

        // Act
        var result = await _authService.RegisterAsync(request);

        // Assert
        result.Success.Should().BeFalse();
        result.Token.Should().BeNull();
        result.Errors.Should().Contain("User with this email already exists");
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsSuccess()
    {
        // Arrange
        var user = await CreateTestUserAsync("login@example.com");
        var request = new LoginRequest
        {
            Email = "login@example.com",
            Password = "ValidPassword123!"
        };

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        result.Success.Should().BeTrue();
        result.Token.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.UserId.Should().Be(user.Id);
        result.Email.Should().Be(user.Email);
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public async Task LoginAsync_WithInvalidEmail_ReturnsError()
    {
        // Arrange
        var request = new LoginRequest
        {
            Email = "nonexistent@example.com",
            Password = "Password123!"
        };

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        result.Success.Should().BeFalse();
        result.Token.Should().BeNull();
        result.Errors.Should().Contain("Invalid email or password");
    }

    [Fact]
    public async Task LoginAsync_WithInvalidPassword_ReturnsError()
    {
        // Arrange
        var user = await CreateTestUserAsync("login@example.com");
        var request = new LoginRequest
        {
            Email = "login@example.com",
            Password = "WrongPassword123!"
        };

        // Act
        var result = await _authService.LoginAsync(request);

        // Assert
        result.Success.Should().BeFalse();
        result.Token.Should().BeNull();
        result.Errors.Should().Contain("Invalid email or password");
    }

    [Fact]
    public async Task RefreshTokenAsync_WithValidToken_ReturnsNewTokens()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var refreshToken = new RefreshToken
        {
            Token = Convert.ToBase64String(Guid.NewGuid().ToByteArray()),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };
        Context.RefreshTokens.Add(refreshToken);
        await Context.SaveChangesAsync();

        // Act
        var result = await _authService.RefreshTokenAsync(refreshToken.Token);

        // Assert
        result.Success.Should().BeTrue();
        result.Token.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBeNullOrEmpty();
        result.RefreshToken.Should().NotBe(refreshToken.Token); // Should be rotated
        result.UserId.Should().Be(user.Id);
        result.Errors.Should().BeEmpty();

        // Verify old token was revoked
        var oldToken = Context.RefreshTokens.FirstOrDefault(rt => rt.Token == refreshToken.Token);
        oldToken.Should().NotBeNull();
        oldToken!.RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task RefreshTokenAsync_WithInvalidToken_ReturnsError()
    {
        // Arrange
        var invalidToken = "invalid-token";

        // Act
        var result = await _authService.RefreshTokenAsync(invalidToken);

        // Assert
        result.Success.Should().BeFalse();
        result.Token.Should().BeNull();
        result.Errors.Should().Contain("Invalid or expired refresh token");
    }

    [Fact]
    public async Task RefreshTokenAsync_WithExpiredToken_ReturnsError()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var expiredToken = new RefreshToken
        {
            Token = Convert.ToBase64String(Guid.NewGuid().ToByteArray()),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-31),
            ExpiresAt = DateTime.UtcNow.AddDays(-1)
        };
        Context.RefreshTokens.Add(expiredToken);
        await Context.SaveChangesAsync();

        // Act
        var result = await _authService.RefreshTokenAsync(expiredToken.Token);

        // Assert
        result.Success.Should().BeFalse();
        result.Errors.Should().Contain("Invalid or expired refresh token");
    }

    [Fact]
    public async Task LogoutAsync_RevokesAllActiveTokens()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var token1 = new RefreshToken
        {
            Token = Convert.ToBase64String(Guid.NewGuid().ToByteArray()),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };
        var token2 = new RefreshToken
        {
            Token = Convert.ToBase64String(Guid.NewGuid().ToByteArray()),
            UserId = user.Id,
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddDays(30)
        };
        Context.RefreshTokens.AddRange(token1, token2);
        await Context.SaveChangesAsync();

        // Act
        var result = await _authService.LogoutAsync(user.Id);

        // Assert
        result.Should().BeTrue();
        var tokens = Context.RefreshTokens
            .Where(t => t.UserId == user.Id)
            .ToList();
        tokens.Should().NotBeEmpty();
        tokens.Should().AllSatisfy(t => t.RevokedAt.Should().NotBeNull());
    }

    [Fact]
    public async Task ChangePasswordAsync_WithValidData_ReturnsTrue()
    {
        // Arrange
        var user = await CreateTestUserAsync();

        // Act
        var result = await _authService.ChangePasswordAsync(
            user.Id,
            "CurrentPassword123!",
            "NewPassword123!");

        // Assert
        result.Should().BeTrue();

        // Verify all tokens were revoked
        var tokens = Context.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .ToList();
        tokens.Should().BeEmpty();
    }

    [Fact]
    public async Task ChangePasswordAsync_WithInvalidUserId_ReturnsFalse()
    {
        // Arrange
        var invalidUserId = Guid.NewGuid().ToString();

        // Act
        var result = await _authService.ChangePasswordAsync(
            invalidUserId,
            "CurrentPassword123!",
            "NewPassword123!");

        // Assert
        result.Should().BeFalse();
    }
}

