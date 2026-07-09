using SharedModels.DTO;

namespace HeroHubRest.Interfaces.Notifications
{
    public interface INotificationService
    {
        Task<List<NotificationItemDto>> GetUnreadNotificationsAsync(string userId);
        Task<bool> CreateNotificationAsync(NotificationItemDto notification);
        Task<bool> MarkAsReadAsync(int notificationId);
        Task<bool> MarkAllAsReadAsync(string userId);
        Task<bool> MarkAllAsReadApplicationAsync(string ApplicationID, string Platform);
        Task<bool> DeleteNotificationAsync(int notificationId);
        Task SendTestNotificationAsync(string userId, string message);
        Task<List<NotificationItemDto>> GetUserNotificationsAsync(string userId);


    }
}
