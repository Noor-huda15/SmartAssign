using SmartAssignFinal.Models;

namespace SmartAssignFinal.Services
{
    public interface INotificationService
    {
        void AddNotification(int userId, string title, string message, string link);
        List<Notification> GetUnreadNotifications(int userId);
        List<Notification> GetAllNotifications(int userId);
        int GetUnreadCount(int userId);
        void MarkAsRead(int notificationId);
        void MarkAllAsRead(int userId);
        void DeleteNotification(int notificationId);
    }
}