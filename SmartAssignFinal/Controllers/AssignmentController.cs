#nullable disable

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using SmartAssignFinal.Services;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace SmartAssignFinal.Controllers
{
    public class AssignmentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly INotificationService _notificationService;

        public AssignmentController(ApplicationDbContext context, IAuthService authService, INotificationService notificationService)
        {
            _context = context;
            _authService = authService;
            _notificationService = notificationService;
        }

        // GET: Assignment/Create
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
            ViewBag.UserName = user.Name;
            ViewBag.UserRole = user.Role;
            return View();
        }

        // POST: Assignment/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Assignment model)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            // Get the class to get department and semester info
            var classItem = await _context.Classes.FindAsync(model.ClassId);
            if (classItem == null)
            {
                return NotFound();
            }

            model.TeacherId = user.Id;
            model.CreatedAt = DateTime.Now;

            _context.Assignments.Add(model);
            await _context.SaveChangesAsync();

            // ========== SEND NOTIFICATIONS TO ALL STUDENTS IN THE CLASS ==========
            // Get students by department and semester (matching how StudentDashboard works)
            Thread notificationThread = new Thread(() =>
            {
                try
                {
                    using (var scope = HttpContext.RequestServices.CreateScope())
                    {
                        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                        // Get all students in this department and semester (same as your StudentDashboard logic)
                        var students = dbContext.Users
                            .Where(u => u.Role == "Student"
                                && u.Department == classItem.Department
                                && u.Semester == classItem.Semester)
                            .Select(u => u.Id)
                            .ToList();

                        string shortTitle = model.Title.Length > 50 ? model.Title.Substring(0, 47) + "..." : model.Title;
                        string dueDateStr = model.DueDate.ToString("MMM dd, yyyy");

                        foreach (var studentId in students)
                        {
                            notificationService.AddNotification(
                                studentId,
                                "📚 New Assignment Posted",
                                $"New assignment \"{shortTitle}\" is due on {dueDateStr}",
                                $"/Assignment/ViewAssignment/{model.Id}"
                            );
                        }

                        System.Diagnostics.Debug.WriteLine($"Sent {students.Count} notifications to students for assignment '{model.Title}'");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Assignment notification error: {ex.Message}");
                }
            });
            notificationThread.IsBackground = true;
            notificationThread.Start();
            // ================================================================

            TempData["Success"] = "Assignment created successfully! Students have been notified.";
            return RedirectToAction("ViewClass", "Class", new { id = model.ClassId });
        }

        // GET: Assignment/ViewAssignment/5
        [HttpGet]
        public async Task<IActionResult> ViewAssignment(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var assignment = await _context.Assignments
                .Include(a => a.Class)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (assignment == null)
            {
                return NotFound();
            }

            var submissions = await _context.Submissions
                .Include(s => s.Student)
                .Where(s => s.AssignmentId == id)
                .ToListAsync();

            var studentSubmission = await _context.Submissions
                .FirstOrDefaultAsync(s => s.AssignmentId == id && s.StudentId == user.Id);

            // Load questions
            var questions = await _context.Questions
                .Include(q => q.Student)
                .Where(q => q.AssignmentId == id)
                .OrderByDescending(q => q.AskedAt)
                .ToListAsync();

            ViewBag.Assignment = assignment;
            ViewBag.Submissions = submissions;
            ViewBag.StudentSubmission = studentSubmission;
            ViewBag.UserRole = user.Role;
            ViewBag.UserId = user.Id;
            ViewBag.UserName = user.Name;
            ViewBag.Questions = questions;

            return View();
        }

        // GET: Assignment/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            var assignment = await _context.Assignments.FindAsync(id);
            if (assignment == null)
            {
                return NotFound();
            }

            ViewBag.UserName = user.Name;
            ViewBag.UserRole = user.Role;
            return View(assignment);
        }

        // POST: Assignment/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Assignment model)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            if (id != model.Id)
            {
                return NotFound();
            }

            var assignment = await _context.Assignments.FindAsync(id);
            if (assignment == null)
            {
                return NotFound();
            }

            assignment.Title = model.Title;
            assignment.Description = model.Description;
            assignment.DueDate = model.DueDate;
            assignment.MaxMarks = model.MaxMarks;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Assignment updated successfully!";
            return RedirectToAction("ViewAssignment", new { id = model.Id });
        }

        // GET: Assignment/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            var assignment = await _context.Assignments
                .Include(a => a.Class)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (assignment == null)
            {
                return NotFound();
            }

            ViewBag.UserName = user.Name;
            ViewBag.UserRole = user.Role;
            return View(assignment);
        }

        // POST: Assignment/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                return RedirectToAction("Login", "Account");
            }

            var assignment = await _context.Assignments.FindAsync(id);
            if (assignment != null)
            {
                _context.Assignments.Remove(assignment);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("ViewClass", "Class", new { id = assignment?.ClassId });
        }

        // GET: Assignment/ExportGrades/5
        [HttpGet]
        public async Task<IActionResult> ExportGrades(int id)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var assignment = await _context.Assignments.FindAsync(id);
            if (assignment == null) return NotFound();

            var submissions = await _context.Submissions
                .Include(s => s.Student)
                .Where(s => s.AssignmentId == id)
                .ToListAsync();

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Grades");

                // Headers
                worksheet.Cells[1, 1].Value = "Student Name";
                worksheet.Cells[1, 2].Value = "Student Email";
                worksheet.Cells[1, 3].Value = "Submitted Date";
                worksheet.Cells[1, 4].Value = "Grade";
                worksheet.Cells[1, 5].Value = "Max Marks";
                worksheet.Cells[1, 6].Value = "Plagiarism %";
                worksheet.Cells[1, 7].Value = "Feedback";

                using (var range = worksheet.Cells[1, 1, 1, 7])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightGray);
                }

                // Data
                for (int i = 0; i < submissions.Count; i++)
                {
                    var s = submissions[i];
                    worksheet.Cells[i + 2, 1].Value = s.Student?.Name;
                    worksheet.Cells[i + 2, 2].Value = s.Student?.Email;
                    worksheet.Cells[i + 2, 3].Value = s.SubmittedAt.ToString("yyyy-MM-dd");
                    worksheet.Cells[i + 2, 4].Value = s.Grade ?? 0;
                    worksheet.Cells[i + 2, 5].Value = assignment.MaxMarks;
                    worksheet.Cells[i + 2, 6].Value = s.PlagiarismScore ?? 0;
                    worksheet.Cells[i + 2, 7].Value = s.Feedback ?? "";
                }

                worksheet.Cells.AutoFitColumns();

                var stream = new MemoryStream();
                package.SaveAs(stream);
                stream.Position = 0;

                return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"{assignment.Title}_Grades.xlsx");
            }
        }
    }
}