using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using SmartAssignFinal.Services;

namespace SmartAssignFinal.Controllers
{
    public class NotificationController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly INotificationService _notificationService;

        public NotificationController(ApplicationDbContext context, IAuthService authService, INotificationService notificationService)
        {
            _context = context;
            _authService = authService;
            _notificationService = notificationService;
        }

        public async Task<IActionResult> Index()
        {
            var user = _authService.GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var notifications = await _context.Notifications
                .Where(n => n.UserId == user.Id)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            ViewBag.Notifications = notifications;
            return View();
        }

        [HttpPost]
        public IActionResult MarkAsRead(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null) return Unauthorized();

            _notificationService.MarkAsRead(id);
            return Ok();
        }

        [HttpPost]
        public IActionResult MarkAllAsRead()
        {
            var user = _authService.GetCurrentUser();
            if (user == null) return Unauthorized();

            _notificationService.MarkAllAsRead(user.Id);
            return Ok();
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null) return Unauthorized();

            _notificationService.DeleteNotification(id);
            return Ok();
        }
    }
}