using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Models;
using System.Collections.Generic;

namespace FandomSocialNetwork.API.Tests.Helpers;

public abstract class TestBase : IDisposable
{
    protected ApplicationDbContext Context { get; }
    protected Mock<UserManager<ApplicationUser>> UserManagerMock { get; }
    protected Mock<SignInManager<ApplicationUser>> SignInManagerMock { get; }
    protected IConfiguration Configuration { get; }
    protected Mock<ILogger<T>> GetLoggerMock<T>() => new Mock<ILogger<T>>();

    protected TestBase()
    {
        // Setup InMemory Database
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        Context = new ApplicationDbContext(options);

        // Setup UserManager Mock
        var userStore = new Mock<IUserStore<ApplicationUser>>();
        UserManagerMock = new Mock<UserManager<ApplicationUser>>(
            userStore.Object,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!,
            null!);

        // Setup SignInManager Mock
        var contextAccessor = new Mock<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();
        var optionsAccessor = new Mock<Microsoft.Extensions.Options.IOptions<IdentityOptions>>();
        var logger = new Mock<ILogger<SignInManager<ApplicationUser>>>();
        var schemes = new Mock<Microsoft.AspNetCore.Authentication.IAuthenticationSchemeProvider>();
        var confirmation = new Mock<IUserConfirmation<ApplicationUser>>();

        SignInManagerMock = new Mock<SignInManager<ApplicationUser>>(
            UserManagerMock.Object,
            contextAccessor.Object,
            claimsFactory.Object,
            optionsAccessor.Object,
            logger.Object,
            schemes.Object,
            confirmation.Object);

        // Setup Configuration using ConfigurationBuilder (real implementation)
        Configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                { "Jwt:Key", "TestJwtKeyThatIsAtLeast32CharactersLong!" },
                { "Jwt:Issuer", "TestIssuer" },
                { "Jwt:Audience", "TestAudience" },
                { "Jwt:ExpiryInDays", "7" }
            })
            .Build();
    }

    protected async Task<ApplicationUser> CreateTestUserAsync(
        string email = "test@example.com",
        string displayName = "Test User",
        string password = "TestPassword123!")
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(),
            UserName = email,
            Email = email,
            DisplayName = displayName,
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        Context.Users.Add(user);
        await Context.SaveChangesAsync();
        return user;
    }

    protected async Task<Community> CreateTestCommunityAsync(
        string creatorId,
        string name = "Test Community",
        string slug = "test-community")
    {
        var community = new Community
        {
            Name = name,
            Slug = slug,
            Description = "Test Description",
            CreatorId = creatorId,
            IsPublic = true,
            CreatedAt = DateTime.UtcNow
        };

        Context.Communities.Add(community);
        await Context.SaveChangesAsync();
        return community;
    }

    public void Dispose()
    {
        Context.Database.EnsureDeleted();
        Context.Dispose();
    }
}

