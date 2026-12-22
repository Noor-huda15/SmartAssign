using SmartAssignFinal.Data;
using SmartAssignFinal.Models;

namespace SmartAssignFinal.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IServiceScopeFactory _scopeFactory;

        public NotificationService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        public void AddNotification(int userId, string title, string message, string link)
        {
            Thread notificationThread = new Thread(() =>
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                        var userExists = dbContext.Users.Any(u => u.Id == userId);
                        if (!userExists)
                        {
                            System.Diagnostics.Debug.WriteLine($"ERROR: User {userId} does not exist!");
                            return;
                        }

                        var notification = new Notification
                        {
                            UserId = userId,
                            Title = title,
                            Message = message,
                            Link = link,
                            IsRead = false,
                            CreatedAt = DateTime.Now
                        };
                        dbContext.Notifications.Add(notification);
                        dbContext.SaveChanges();
                        System.Diagnostics.Debug.WriteLine($"Notification saved: {title} for user {userId}");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Notification error: {ex.Message}");
                }
            });
            notificationThread.IsBackground = true;
            notificationThread.Start();
        }

        public List<Notification> GetUnreadNotifications(int userId)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                return dbContext.Notifications
                    .Where(n => n.UserId == userId && !n.IsRead)
                    .OrderByDescending(n => n.CreatedAt)
                    .ToList();
            }
        }

        public List<Notification> GetAllNotifications(int userId)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                return dbContext.Notifications
                    .Where(n => n.UserId == userId)
                    .OrderByDescending(n => n.CreatedAt)
                    .Take(50)
                    .ToList();
            }
        }

        public int GetUnreadCount(int userId)
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                return dbContext.Notifications.Count(n => n.UserId == userId && !n.IsRead);
            }
        }

        public void MarkAsRead(int notificationId)
        {
            Thread markThread = new Thread(() =>
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                        var notification = dbContext.Notifications.Find(notificationId);
                        if (notification != null)
                        {
                            notification.IsRead = true;
                            dbContext.SaveChanges();
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"MarkAsRead error: {ex.Message}");
                }
            });
            markThread.IsBackground = true;
            markThread.Start();
        }

        public void MarkAllAsRead(int userId)
        {
            Thread markAllThread = new Thread(() =>
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                        var notifications = dbContext.Notifications
                            .Where(n => n.UserId == userId && !n.IsRead)
                            .ToList();

                        foreach (var notification in notifications)
                        {
                            notification.IsRead = true;
                        }
                        dbContext.SaveChanges();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"MarkAllAsRead error: {ex.Message}");
                }
            });
            markAllThread.IsBackground = true;
            markAllThread.Start();
        }

        public void DeleteNotification(int notificationId)
        {
            Thread deleteThread = new Thread(() =>
            {
                try
                {
                    using (var scope = _scopeFactory.CreateScope())
                    {
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                        var notification = dbContext.Notifications.Find(notificationId);
                        if (notification != null)
                        {
                            dbContext.Notifications.Remove(notification);
                            dbContext.SaveChanges();
                            System.Diagnostics.Debug.WriteLine($"Notification {notificationId} DELETED");
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"DeleteNotification error: {ex.Message}");
                }
            });
            deleteThread.IsBackground = true;
            deleteThread.Start();
        }
    }
}