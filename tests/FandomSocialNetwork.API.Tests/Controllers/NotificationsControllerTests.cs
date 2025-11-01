using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;
using FandomSocialNetwork.API.Controllers;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Controllers;

public class NotificationsControllerTests : ControllerTestBase
{
    private readonly NotificationsController _controller;
    private readonly Mock<INotificationService> _notificationServiceMock;

    public NotificationsControllerTests()
    {
        _notificationServiceMock = new Mock<INotificationService>();
        _controller = new NotificationsController(_notificationServiceMock.Object);
    }

    [Fact]
    public async Task GetNotifications_WithAuthorizedUser_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var notifications = new List<Notification>
        {
            new Notification { Id = 1, Title = "Notification 1", UserId = userId },
            new Notification { Id = 2, Title = "Notification 2", UserId = userId }
        };

        SetupAuthorizedUser(_controller, userId);
        _notificationServiceMock.Setup(s => s.GetUserNotificationsAsync(userId, 1, 20))
            .ReturnsAsync(notifications);

        // Act
        var result = await _controller.GetNotifications();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(notifications);
    }

    [Fact]
    public async Task GetById_WithValidId_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";
        var notification = new Notification
        {
            Id = 1,
            Title = "Test Notification",
            UserId = userId
        };

        SetupAuthorizedUser(_controller, userId);
        _notificationServiceMock.Setup(s => s.GetByIdAsync(1))
            .ReturnsAsync(notification);

        // Act
        var result = await _controller.GetById(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().BeEquivalentTo(notification);
    }

    [Fact]
    public async Task MarkAsRead_WithValidId_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _notificationServiceMock.Setup(s => s.MarkAsReadAsync(1, userId))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.MarkAsRead(1);

        // Assert
        result.Should().BeOfType<OkObjectResult>();
        var okResult = result as OkObjectResult;
        okResult!.Value.Should().Be("Notification marked as read");
    }

    [Fact]
    public async Task GetUnreadCount_ReturnsOk()
    {
        // Arrange
        var userId = "user-id";

        SetupAuthorizedUser(_controller, userId);
        _notificationServiceMock.Setup(s => s.GetUnreadCountAsync(userId))
            .ReturnsAsync(5);

        // Act
        var result = await _controller.GetUnreadCount();

        // Assert
        result.Should().BeOfType<OkObjectResult>();
    }
}

