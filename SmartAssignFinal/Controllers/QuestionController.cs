using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using SmartAssignFinal.Services;

namespace SmartAssignFinal.Controllers
{
    public class QuestionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;
        private readonly INotificationService _notificationService;

        public QuestionController(ApplicationDbContext context, IAuthService authService, INotificationService notificationService)
        {
            _context = context;
            _authService = authService;
            _notificationService = notificationService;
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ask(int assignmentId, string questionText)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Student")
            {
                return RedirectToAction("Login", "Account");
            }

            if (string.IsNullOrWhiteSpace(questionText))
            {
                TempData["Error"] = "Question cannot be empty.";
                return RedirectToAction("ViewAssignment", "Assignment", new { id = assignmentId });
            }

            var assignment = await _context.Assignments
                .Include(a => a.Class)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (assignment == null)
            {
                TempData["Error"] = "Assignment not found.";
                return RedirectToAction("ViewAssignment", "Assignment", new { id = assignmentId });
            }

            var question = new Question
            {
                AssignmentId = assignmentId,
                StudentId = user.Id,
                QuestionText = questionText,
                AskedAt = DateTime.Now
            };

            _context.Questions.Add(question);
            await _context.SaveChangesAsync();

            // ONLY ONE NOTIFICATION - NO DUPLICATE
            string shortQuestion = questionText.Length > 60 ? questionText.Substring(0, 57) + "..." : questionText;

            _notificationService.AddNotification(
                assignment.TeacherId,
                "❓ New Question from Student",
                $"{user.Name} asked: \"{shortQuestion}\"",
                $"/Assignment/ViewAssignment/{assignmentId}#question-{question.Id}"
            );

            TempData["Success"] = "Question posted! Teacher has been notified.";
            return RedirectToAction("ViewAssignment", "Assignment", new { id = assignmentId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Answer(int questionId, string answerText)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
            {
                TempData["Error"] = "Only teachers can answer questions.";
                return RedirectToAction("Login", "Account");
            }

            var question = await _context.Questions
                .Include(q => q.Student)
                .Include(q => q.Assignment)
                .FirstOrDefaultAsync(q => q.Id == questionId);

            if (question == null)
            {
                TempData["Error"] = "Question not found.";
                return RedirectToAction("ViewAssignment", "Assignment", new { id = 0 });
            }

            question.AnswerText = answerText;
            question.AnsweredAt = DateTime.Now;

            await _context.SaveChangesAsync();

            // ========== SEND NOTIFICATION TO STUDENT ==========
            string teacherName = user.Name;
            string shortAnswer = answerText.Length > 60 ? answerText.Substring(0, 57) + "..." : answerText;

            _notificationService.AddNotification(
                question.StudentId,
                "✅ Your Question Was Answered",
                $"Teacher {teacherName} responded: \"{shortAnswer}\"",
                $"/Assignment/ViewAssignment/{question.AssignmentId}#question-{questionId}"
            );

            System.Diagnostics.Debug.WriteLine($"Answer notification sent to student {question.StudentId}");
            // ==================================================

            TempData["Success"] = "Answer posted successfully! Student has been notified.";
            return RedirectToAction("ViewAssignment", "Assignment", new { id = question.AssignmentId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int questionId)
        {
            var user = _authService.GetCurrentUser();
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var question = await _context.Questions.FindAsync(questionId);
            if (question == null)
            {
                return NotFound();
            }

            if (user.Role != "Teacher" && question.StudentId != user.Id)
            {
                return Unauthorized();
            }

            var assignmentId = question.AssignmentId;
            _context.Questions.Remove(question);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Question deleted!";
            return RedirectToAction("ViewAssignment", "Assignment", new { id = assignmentId });
        }
    }
}