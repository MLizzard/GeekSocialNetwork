using FandomSocialNetwork.API.Models;

namespace FandomSocialNetwork.API.Services;

public interface INotificationService
{
    Task<IEnumerable<Notification>> GetUserNotificationsAsync(string userId, int page = 1, int pageSize = 20);
    Task<Notification?> GetByIdAsync(int id);
    Task<Notification> CreateAsync(CreateNotificationRequest request);
    Task<bool> MarkAsReadAsync(int id, string userId);
    Task<bool> MarkAllAsReadAsync(string userId);
    Task<int> GetUnreadCountAsync(string userId);
    Task<bool> DeleteAsync(int id, string userId);
}

public class CreateNotificationRequest
{
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public int? RelatedEntityId { get; set; }
}

