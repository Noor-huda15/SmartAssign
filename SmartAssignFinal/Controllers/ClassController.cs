using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using SmartAssignFinal.Services;

namespace SmartAssignFinal.Controllers
{
    public class ClassController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;

        public ClassController(ApplicationDbContext context, IAuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        // GET: Class/Create
        [HttpGet]
        public IActionResult Create()
        {
            var user = _authService.GetCurrentUser();
            if (user?.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            ViewBag.UserName = user.Name;
            ViewBag.UserRole = user.Role;
            return View();
        }

        // POST: Class/Create
        [HttpPost]
        public async Task<IActionResult> Create(Class model)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            model.TeacherId = user.Id;
            model.ClassCode = "CS" + DateTime.Now.Ticks.ToString().Substring(0, 6);
            model.Department = "CS";
            model.CreatedAt = DateTime.Now;

            _context.Classes.Add(model);
            await _context.SaveChangesAsync();

            return RedirectToAction("TeacherDashboard", "Dashboard");
        }

        // GET: Class/ViewClass/5
        [HttpGet]
        public async Task<IActionResult> ViewClass(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var classItem = await _context.Classes
                .Include(c => c.Teacher)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (classItem == null)
            {
                return NotFound();
            }

            // Check if student has access
            if (user.Role == "Student" && (classItem.Semester != user.Semester || classItem.Department != user.Department))
            {
                return Unauthorized();
            }

            var assignments = await _context.Assignments
                .Where(a => a.ClassId == id)
                .ToListAsync();

            // Get announcements for this class
            var announcements = await _context.Announcements
                .Where(a => a.ClassId == id)
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            ViewBag.Class = classItem;
            ViewBag.Assignments = assignments;
            ViewBag.Announcements = announcements;
            ViewBag.UserRole = user.Role;
            ViewBag.UserId = user.Id;
            ViewBag.UserName = user.Name;

            return View();
        }

        // GET: Class/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            var user = _authService.GetCurrentUser();
            if (id == null)
            {
                return NotFound();
            }

            var classItem = await _context.Classes
                .FirstOrDefaultAsync(m => m.Id == id);

            if (classItem == null)
            {
                return NotFound();
            }

            ViewBag.UserName = user?.Name ?? "Teacher";
            ViewBag.UserRole = user?.Role ?? "Teacher";
            return View(classItem);
        }

        // POST: Class/DeleteConfirmed/5
        [HttpPost, ActionName("DeleteConfirmed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var classItem = await _context.Classes.FindAsync(id);

            if (classItem != null)
            {
                _context.Classes.Remove(classItem);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("TeacherDashboard", "Dashboard");
        }
    }
}