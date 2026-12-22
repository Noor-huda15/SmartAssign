using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using SmartAssignFinal.Services;

namespace SmartAssignFinal.Controllers
{
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly INotificationService _notificationService;

        public DashboardController(ApplicationDbContext context, IAuthService authService, INotificationService notificationService)
        {
            _context = context;
            _authService = authService;
            _notificationService = notificationService;
        }

        public IActionResult Dashboard()
        {
            if (!_authService.IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            var user = _authService.GetCurrentUser();
            if (user?.Role == "Teacher")
            {
                return RedirectToAction("TeacherDashboard");
            }
            return RedirectToAction("StudentDashboard");
        }

        public async Task<IActionResult> StudentDashboard()
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Student")
            {
                return RedirectToAction("Login", "Account");
            }

            var classes = await _context.Classes
                .Where(c => c.Department == user.Department && c.Semester == user.Semester)
                .Include(c => c.Teacher)
                .ToListAsync();

            var submissions = await _context.Submissions
                .Include(s => s.Assignment)
                .Where(s => s.StudentId == user.Id)
                .ToListAsync();

            var notifications = await _context.Notifications
                .Where(n => n.UserId == user.Id)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .ToListAsync();

            var unreadCount = notifications.Count(n => !n.IsRead);

            ViewBag.Classes = classes;
            ViewBag.Submissions = submissions;
            ViewBag.UserName = user.Name;
            ViewBag.UnreadCount = unreadCount;
            ViewBag.Notifications = notifications;

            return View();
        }

        public async Task<IActionResult> TeacherDashboard()
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            var classes = await _context.Classes
                .Where(c => c.TeacherId == user.Id)
                .Include(c => c.Teacher)
                .ToListAsync();

            var submissions = await _context.Submissions
                .Include(s => s.Assignment)
                .Include(s => s.Student)
                .Where(s => s.Assignment != null && s.Assignment.TeacherId == user.Id)
                .ToListAsync();

            
            var allNotifications = await _context.Notifications
                .Where(n => n.UserId == user.Id)
                .OrderByDescending(n => n.CreatedAt)
                .Take(50)
                .ToListAsync();

            var unreadCount = allNotifications.Count(n => !n.IsRead);

            ViewBag.Classes = classes;
            ViewBag.Submissions = submissions;
            ViewBag.UserName = user.Name;
            ViewBag.UnreadCount = unreadCount;
            ViewBag.Notifications = allNotifications; 
            // Debug output
            System.Diagnostics.Debug.WriteLine($"=== TEACHER DASHBOARD ===");
            System.Diagnostics.Debug.WriteLine($"Teacher: {user.Name}");
            System.Diagnostics.Debug.WriteLine($"Notifications found: {allNotifications.Count}");
            System.Diagnostics.Debug.WriteLine($"Unread count: {unreadCount}");

            foreach (var n in allNotifications)
            {
                System.Diagnostics.Debug.WriteLine($"Notif: ID={n.Id}, Title={n.Title}, IsRead={n.IsRead}");
            }

            return View();
        }
    }
}