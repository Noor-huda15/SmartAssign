using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using SmartAssignFinal.Services;

namespace SmartAssignFinal.Controllers
{
    public class AnnouncementController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly INotificationService _notificationService;

        public AnnouncementController(ApplicationDbContext context, IAuthService authService, INotificationService notificationService)
        {
            _context = context;
            _authService = authService;
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int classId)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            var classItem = await _context.Classes.FindAsync(classId);
            if (classItem == null || classItem.TeacherId != user.Id)
            {
                return NotFound();
            }

            ViewBag.ClassId = classId;
            ViewBag.ClassName = classItem.Title;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Announcement model)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            var classItem = await _context.Classes.FindAsync(model.ClassId);
            if (classItem == null)
            {
                return NotFound();
            }

            model.TeacherId = user.Id;
            model.CreatedAt = DateTime.Now;

            _context.Announcements.Add(model);
            await _context.SaveChangesAsync();

            // ========== SEND NOTIFICATIONS TO STUDENTS ==========
            // Get all students in this department and semester
            var students = await _context.Users
                .Where(u => u.Role == "Student"
                    && u.Department == classItem.Department
                    && u.Semester == classItem.Semester)
                .Select(u => u.Id)
                .ToListAsync();

            string shortTitle = model.Title.Length > 50 ? model.Title.Substring(0, 47) + "..." : model.Title;
            string shortContent = model.Content.Length > 80 ? model.Content.Substring(0, 77) + "..." : model.Content;

            foreach (var studentId in students)
            {
                // Send notification directly (not in background thread for testing)
                _notificationService.AddNotification(
                    studentId,
                    "📢 New Announcement",
                    $"\"{shortTitle}\" - {shortContent}",
                    $"/Class/ViewClass/{model.ClassId}"
                );
            }

            System.Diagnostics.Debug.WriteLine($"Sent {students.Count} notifications for announcement '{model.Title}'");
            // ==================================================

            TempData["Success"] = $"Announcement posted successfully! {students.Count} students notified.";
            return RedirectToAction("ViewClass", "Class", new { id = model.ClassId });
        }
    }
}