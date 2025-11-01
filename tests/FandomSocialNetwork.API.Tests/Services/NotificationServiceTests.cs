using FluentAssertions;
using Microsoft.AspNetCore.SignalR;
using Moq;
using FandomSocialNetwork.API.Data;
using FandomSocialNetwork.API.Hubs;
using FandomSocialNetwork.API.Models;
using FandomSocialNetwork.API.Services;
using FandomSocialNetwork.API.Tests.Helpers;
using Xunit;

namespace FandomSocialNetwork.API.Tests.Services;

public class NotificationServiceTests : TestBase
{
    private readonly NotificationService _notificationService;
    private readonly Mock<IHubContext<NotificationHub>> _hubContextMock;
    private readonly Mock<IClientProxy> _clientProxyMock;

    public NotificationServiceTests()
    {
        _clientProxyMock = new Mock<IClientProxy>();
        
        _hubContextMock = new Mock<IHubContext<NotificationHub>>();
        _hubContextMock.Setup(h => h.Clients.Group(It.IsAny<string>()))
            .Returns(_clientProxyMock.Object);

        _notificationService = new NotificationService(Context, _hubContextMock.Object);
    }

    [Fact]
    public async Task GetUserNotificationsAsync_ReturnsUserNotifications()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        
        var notification1 = new Notification
        {
            UserId = user1.Id,
            Title = "Notification 1",
            Message = "Message 1",
            Type = NotificationType.NewLike,
            CreatedAt = DateTime.UtcNow
        };
        var notification2 = new Notification
        {
            UserId = user1.Id,
            Title = "Notification 2",
            Message = "Message 2",
            Type = NotificationType.NewComment,
            CreatedAt = DateTime.UtcNow.AddMinutes(1)
        };
        var notification3 = new Notification
        {
            UserId = user2.Id,
            Title = "Notification 3",
            Message = "Message 3",
            Type = NotificationType.NewFollower,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.AddRange(notification1, notification2, notification3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _notificationService.GetUserNotificationsAsync(user1.Id);

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(n => n.Id == notification1.Id);
        result.Should().Contain(n => n.Id == notification2.Id);
        result.Should().NotContain(n => n.Id == notification3.Id);
    }

    [Fact]
    public async Task GetUserNotificationsAsync_WithPagination_ReturnsCorrectPage()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        for (int i = 1; i <= 25; i++)
        {
            var notification = new Notification
            {
                UserId = user.Id,
                Title = $"Notification {i}",
                Message = $"Message {i}",
                Type = NotificationType.NewLike,
                CreatedAt = DateTime.UtcNow.AddMinutes(i)
            };
            Context.Notifications.Add(notification);
        }
        await Context.SaveChangesAsync();

        // Act
        var page1 = await _notificationService.GetUserNotificationsAsync(user.Id, page: 1, pageSize: 10);
        var page2 = await _notificationService.GetUserNotificationsAsync(user.Id, page: 2, pageSize: 10);

        // Assert
        page1.Should().HaveCount(10);
        page2.Should().HaveCount(10);
        page1.Should().NotIntersectWith(page2);
    }

    [Fact]
    public async Task GetByIdAsync_WithValidId_ReturnsNotification()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var notification = new Notification
        {
            UserId = user.Id,
            Title = "Test Notification",
            Message = "Test Message",
            Type = NotificationType.NewLike,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.Add(notification);
        await Context.SaveChangesAsync();

        // Act
        var result = await _notificationService.GetByIdAsync(notification.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(notification.Id);
        result.Title.Should().Be("Test Notification");
        result.Message.Should().Be("Test Message");
    }

    [Fact]
    public async Task GetByIdAsync_WithInvalidId_ReturnsNull()
    {
        // Act
        var result = await _notificationService.GetByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_CreatesNotification()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var request = new CreateNotificationRequest
        {
            UserId = user.Id,
            Title = "New Notification",
            Message = "New Message",
            Type = NotificationType.NewLike,
            RelatedEntityId = 123
        };

        // Act
        var result = await _notificationService.CreateAsync(request);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().BeGreaterThan(0);
        result.UserId.Should().Be(user.Id);
        result.Title.Should().Be("New Notification");
        result.Message.Should().Be("New Message");
        result.Type.Should().Be(NotificationType.NewLike);
        result.RelatedEntityId.Should().Be(123);
        result.IsRead.Should().BeFalse();
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));

        // Verify notification was saved
        var savedNotification = Context.Notifications.Find(result.Id);
        savedNotification.Should().NotBeNull();

        // Verify SignalR was called
        _hubContextMock.Verify(h => h.Clients.Group($"user_{user.Id}"), Times.Once);
    }

    [Fact]
    public async Task MarkAsReadAsync_WithValidNotification_MarksAsRead()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var notification = new Notification
        {
            UserId = user.Id,
            Title = "Test Notification",
            Message = "Test Message",
            Type = NotificationType.NewLike,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.Add(notification);
        await Context.SaveChangesAsync();

        // Act
        var result = await _notificationService.MarkAsReadAsync(notification.Id, user.Id);

        // Assert
        result.Should().BeTrue();
        var updatedNotification = Context.Notifications.Find(notification.Id);
        updatedNotification!.IsRead.Should().BeTrue();
    }

    [Fact]
    public async Task MarkAsReadAsync_WithInvalidId_ReturnsFalse()
    {
        // Arrange
        var user = await CreateTestUserAsync();

        // Act
        var result = await _notificationService.MarkAsReadAsync(999, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task MarkAsReadAsync_WithDifferentUser_ReturnsFalse()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var notification = new Notification
        {
            UserId = user1.Id,
            Title = "Test Notification",
            Message = "Test Message",
            Type = NotificationType.NewLike,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.Add(notification);
        await Context.SaveChangesAsync();

        // Act
        var result = await _notificationService.MarkAsReadAsync(notification.Id, user2.Id);

        // Assert
        result.Should().BeFalse();
        var notificationAfter = Context.Notifications.Find(notification.Id);
        notificationAfter!.IsRead.Should().BeFalse();
    }

    [Fact]
    public async Task MarkAllAsReadAsync_MarksAllUnreadAsRead()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var notification1 = new Notification
        {
            UserId = user.Id,
            Title = "Notification 1",
            Message = "Message 1",
            Type = NotificationType.NewLike,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        var notification2 = new Notification
        {
            UserId = user.Id,
            Title = "Notification 2",
            Message = "Message 2",
            Type = NotificationType.NewComment,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        var notification3 = new Notification
        {
            UserId = user.Id,
            Title = "Notification 3",
            Message = "Message 3",
            Type = NotificationType.NewFollower,
            IsRead = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.AddRange(notification1, notification2, notification3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _notificationService.MarkAllAsReadAsync(user.Id);

        // Assert
        result.Should().BeTrue();
        var allNotifications = Context.Notifications.Where(n => n.UserId == user.Id).ToList();
        allNotifications.Should().AllSatisfy(n => n.IsRead.Should().BeTrue());
    }

    [Fact]
    public async Task GetUnreadCountAsync_ReturnsCorrectCount()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var notification1 = new Notification
        {
            UserId = user.Id,
            Title = "Notification 1",
            Message = "Message 1",
            Type = NotificationType.NewLike,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        var notification2 = new Notification
        {
            UserId = user.Id,
            Title = "Notification 2",
            Message = "Message 2",
            Type = NotificationType.NewComment,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };
        var notification3 = new Notification
        {
            UserId = user.Id,
            Title = "Notification 3",
            Message = "Message 3",
            Type = NotificationType.NewFollower,
            IsRead = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.AddRange(notification1, notification2, notification3);
        await Context.SaveChangesAsync();

        // Act
        var result = await _notificationService.GetUnreadCountAsync(user.Id);

        // Assert
        result.Should().Be(2);
    }

    [Fact]
    public async Task GetUnreadCountAsync_WithNoUnread_ReturnsZero()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var notification = new Notification
        {
            UserId = user.Id,
            Title = "Notification",
            Message = "Message",
            Type = NotificationType.NewLike,
            IsRead = true,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.Add(notification);
        await Context.SaveChangesAsync();

        // Act
        var result = await _notificationService.GetUnreadCountAsync(user.Id);

        // Assert
        result.Should().Be(0);
    }

    [Fact]
    public async Task DeleteAsync_WithValidNotification_DeletesNotification()
    {
        // Arrange
        var user = await CreateTestUserAsync();
        var notification = new Notification
        {
            UserId = user.Id,
            Title = "Test Notification",
            Message = "Test Message",
            Type = NotificationType.NewLike,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.Add(notification);
        await Context.SaveChangesAsync();
        var notificationId = notification.Id;

        // Act
        var result = await _notificationService.DeleteAsync(notificationId, user.Id);

        // Assert
        result.Should().BeTrue();
        var deletedNotification = Context.Notifications.Find(notificationId);
        deletedNotification.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithInvalidId_ReturnsFalse()
    {
        // Arrange
        var user = await CreateTestUserAsync();

        // Act
        var result = await _notificationService.DeleteAsync(999, user.Id);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_WithDifferentUser_ReturnsFalse()
    {
        // Arrange
        var user1 = await CreateTestUserAsync("user1@example.com", "User 1");
        var user2 = await CreateTestUserAsync("user2@example.com", "User 2");
        var notification = new Notification
        {
            UserId = user1.Id,
            Title = "Test Notification",
            Message = "Test Message",
            Type = NotificationType.NewLike,
            CreatedAt = DateTime.UtcNow
        };
        Context.Notifications.Add(notification);
        await Context.SaveChangesAsync();
        var notificationId = notification.Id;

        // Act
        var result = await _notificationService.DeleteAsync(notificationId, user2.Id);

        // Assert
        result.Should().BeFalse();
        var notificationAfter = Context.Notifications.Find(notificationId);
        notificationAfter.Should().NotBeNull();
    }
}

