#nullable disable

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using SmartAssignFinal.Services;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using Newtonsoft.Json.Linq;

namespace SmartAssignFinal.Controllers
{
    public class MatchedSource
    {
        public string Source { get; set; }
        public double Similarity { get; set; }
        public string MatchedText { get; set; }
    }

    public class StudentMatchResult
    {
        public string StudentName { get; set; }
        public double Similarity { get; set; }
        public List<string> MatchingSentences { get; set; } = new List<string>();
    }

    public class SubmissionController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;
        private readonly IAuthService _authService;
        private readonly IConfiguration _configuration;
        private readonly INotificationService _notificationService;

        public SubmissionController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment, IAuthService authService, IConfiguration configuration, INotificationService notificationService)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
            _authService = authService;
            _configuration = configuration;
            _notificationService = notificationService;
        }

        private string ExtractTextFromPDF(string filePath)
        {
            try
            {
                using var pdf = PdfDocument.Open(filePath);
                var sb = new StringBuilder();
                foreach (var page in pdf.GetPages())
                    sb.Append(page.Text);
                return sb.ToString();
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }

        private string NormalizeText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return "";

            text = text.ToLower();
            text = Regex.Replace(text, @"[^\w\s]", " ");
            text = Regex.Replace(text, @"\s+", " ");
            return text.Trim();
        }

        private double CalculateTextSimilarity(string text1, string text2)
        {
            if (string.IsNullOrEmpty(text1) || string.IsNullOrEmpty(text2))
                return 0;

            text1 = NormalizeText(text1);
            text2 = NormalizeText(text2);

            var words1 = text1.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var words2 = text2.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            if (words1.Length == 0 || words2.Length == 0)
                return 0;

            var common = words1.Intersect(words2).Count();
            var total = words1.Union(words2).Count();

            return (double)common / total * 100;
        }

        private List<string> FindMatchingSentences(string text1, string text2)
        {
            var matches = new List<string>();

            text1 = NormalizeText(text1);
            text2 = NormalizeText(text2);

            var sentences1 = Regex.Split(text1, @"(?<=[.!?])\s+");
            var sentences2 = Regex.Split(text2, @"(?<=[.!?])\s+");

            foreach (var sentence in sentences1)
            {
                if (sentence.Length < 30) continue;

                string trimmedSentence = sentence.Trim();
                if (string.IsNullOrEmpty(trimmedSentence)) continue;

                foreach (var otherSentence in sentences2)
                {
                    string trimmedOther = otherSentence.Trim();
                    if (string.IsNullOrEmpty(trimmedOther)) continue;

                    if (trimmedSentence == trimmedOther ||
                        trimmedSentence.Contains(trimmedOther) ||
                        trimmedOther.Contains(trimmedSentence))
                    {
                        if (!matches.Contains(trimmedSentence))
                            matches.Add(trimmedSentence);
                        break;
                    }

                    var sentenceWords = trimmedSentence.Split(' ');
                    var otherWords = trimmedOther.Split(' ');
                    var commonWords = sentenceWords.Intersect(otherWords).Count();

                    if (sentenceWords.Length > 0 && (double)commonWords / sentenceWords.Length > 0.7)
                    {
                        if (!matches.Contains(trimmedSentence))
                            matches.Add(trimmedSentence);
                        break;
                    }
                }
            }

            return matches;
        }

        private List<StudentMatchResult> CompareWithOtherSubmissions(int currentSubmissionId, int assignmentId, string currentText)
        {
            var results = new List<StudentMatchResult>();

            var otherSubmissions = _context.Submissions
                .Include(s => s.Student)
                .Where(s => s.AssignmentId == assignmentId && s.Id != currentSubmissionId)
                .ToList();

            foreach (var other in otherSubmissions)
            {
                string otherFilePath = Path.Combine(_webHostEnvironment.WebRootPath, other.FilePath.TrimStart('/'));

                if (!System.IO.File.Exists(otherFilePath))
                    continue;

                string otherText = ExtractTextFromPDF(otherFilePath);

                if (string.IsNullOrWhiteSpace(otherText) || otherText.StartsWith("Error"))
                    continue;

                double similarity = CalculateTextSimilarity(currentText, otherText);

                if (similarity > 25)
                {
                    var match = new StudentMatchResult
                    {
                        StudentName = other.Student?.Name ?? "Unknown Student",
                        Similarity = similarity,
                        MatchingSentences = FindMatchingSentences(currentText, otherText)
                    };
                    results.Add(match);
                }
            }

            return results.OrderByDescending(r => r.Similarity).ToList();
        }

        // ==================== GROQ API HELPER METHOD ====================
        private async Task<string> CallGroqAPI(string prompt)
        {
            var groqApiKey = _configuration["Groq:ApiKey"];
            if (string.IsNullOrEmpty(groqApiKey))
            {
                return "Error: Groq API key not configured";
            }

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("Authorization", $"Bearer {groqApiKey}");
            client.Timeout = TimeSpan.FromSeconds(60);

            var requestBody = new
            {
                model = "llama-3.3-70b-versatile",
                messages = new[]
                {
                    new { role = "system", content = "You are an educational AI assistant. Respond with plain text. No markdown. No JSON." },
                    new { role = "user", content = prompt }
                },
                max_tokens = 1000,
                temperature = 0.3
            };

            var json = System.Text.Json.JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await client.PostAsync("https://api.groq.com/openai/v1/chat/completions", content);
            var responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return $"Error: {responseString}";
            }

            var result = JObject.Parse(responseString);
            return result["choices"]?[0]?["message"]?["content"]?.ToString() ?? "";
        }
      
        [HttpGet]
        public async Task<IActionResult> AIGradingSuggestion(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
                return RedirectToAction("Login", "Account");

            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .Include(s => s.Student)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission == null) return NotFound();

            string targetPath = Path.Combine(_webHostEnvironment.WebRootPath, submission.FilePath.TrimStart('/'));
            if (!System.IO.File.Exists(targetPath))
            {
                return Json(new { error = "File not found" });
            }

            string extractedText = ExtractTextFromPDF(targetPath);
            if (string.IsNullOrWhiteSpace(extractedText) || extractedText.StartsWith("Error"))
            {
                return Json(new { error = "Could not extract text from PDF" });
            }

            string textForAnalysis = extractedText.Length > 3000 ? extractedText.Substring(0, 3000) : extractedText;
            int maxMarksInt = (int)submission.Assignment.MaxMarks;

            // SIMPLER STRICTER PROMPT - Checks topic relevance
            var prompt = $@"
Grade this student submission out of {maxMarksInt} marks.

ASSIGNMENT QUESTION: {submission.Assignment.Title}

STUDENT SUBMISSION:
{textForAnalysis}

INSTRUCTIONS:
1. First, determine if the student answered the ACTUAL QUESTION asked.
2. If the submission is OFF-TOPIC (doesn't answer the question), give a MAXIMUM of {Math.Max(5, (int)(maxMarksInt * 0.1))} marks.
3. If partially on-topic, give 30-50% of marks.
4. If fully on-topic and good quality, give 70-100% of marks.

Return ONLY:
Grade: [number]
Feedback: [explain why this grade, mention if off-topic]
TopicRelevance: [Yes/Partially/No]
";

            string aiResponse = await CallGroqAPI(prompt);

            if (aiResponse.StartsWith("Error"))
            {
                return Json(new { error = aiResponse });
            }

            // Parse the response
            int suggestedGrade = maxMarksInt / 2;
            string feedback = "";
            string topicRelevance = "Unknown";

            var lines = aiResponse.Split('\n');
            foreach (var line in lines)
            {
                if (line.StartsWith("Grade:", StringComparison.OrdinalIgnoreCase))
                {
                    string gradePart = line.Substring(6).Trim();
                    var match = Regex.Match(gradePart, @"\d+");
                    if (match.Success && int.TryParse(match.Value, out int parsedGrade))
                    {
                        suggestedGrade = Math.Max(0, Math.Min(parsedGrade, maxMarksInt));
                    }
                }
                else if (line.StartsWith("Feedback:", StringComparison.OrdinalIgnoreCase))
                {
                    feedback = line.Substring(9).Trim();
                }
                else if (line.StartsWith("TopicRelevance:", StringComparison.OrdinalIgnoreCase))
                {
                    topicRelevance = line.Substring(15).Trim();
                }
            }

            // Enforce off-topic penalty
            if (topicRelevance.Equals("No", StringComparison.OrdinalIgnoreCase))
            {
                int maxOffTopicGrade = Math.Max(5, (int)(maxMarksInt * 0.1));
                if (suggestedGrade > maxOffTopicGrade)
                {
                    suggestedGrade = maxOffTopicGrade;
                    feedback = $"⚠️ OFF-TOPIC SUBMISSION: This submission does not address the assignment question. {feedback}";
                }
            }

            return Json(new
            {
                suggestedGrade = suggestedGrade,
                maxMarks = maxMarksInt,
                feedback = feedback,
                topicRelevance = topicRelevance
            });
        }
        [HttpGet]
        public async Task<IActionResult> CheckPlagiarism(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
                return RedirectToAction("Login", "Account");

            var submission = await _context.Submissions
                .Include(s => s.Student)
                .Include(s => s.Assignment)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission == null) return NotFound();

            string targetPath = Path.Combine(_webHostEnvironment.WebRootPath, submission.FilePath.TrimStart('/'));

            if (!System.IO.File.Exists(targetPath))
            {
                TempData["Error"] = "Submission file not found on server.";
                return RedirectToAction("ViewAssignment", "Assignment", new { id = submission.AssignmentId });
            }

            string extractedText = ExtractTextFromPDF(targetPath);

            if (string.IsNullOrWhiteSpace(extractedText) || extractedText.StartsWith("Error"))
            {
                TempData["Error"] = "Could not extract text from this PDF.";
                return RedirectToAction("ViewAssignment", "Assignment", new { id = submission.AssignmentId });
            }

            var studentMatches = CompareWithOtherSubmissions(submission.Id, submission.AssignmentId, extractedText);

            double overallScore = 0;
            if (studentMatches.Any())
            {
                overallScore = studentMatches.Average(m => m.Similarity);
                if (overallScore > 100) overallScore = 100;
            }

            // FIX: Round the score to 1 decimal place
            overallScore = Math.Round(overallScore, 1);

            // Also round each match's similarity score
            foreach (var match in studentMatches)
            {
                match.Similarity = Math.Round(match.Similarity, 1);
            }

            submission.PlagiarismScore = overallScore;
            await _context.SaveChangesAsync();

            ViewBag.PlagiarismScore = overallScore;
            ViewBag.SubmissionId = id;
            ViewBag.StudentName = submission.Student?.Name;
            ViewBag.FileName = submission.FileName;
            ViewBag.AssignmentId = submission.AssignmentId;
            ViewBag.StudentMatches = studentMatches;
            ViewBag.MatchCount = studentMatches.Count;
            ViewBag.UserName = user.Name;
            ViewBag.UserRole = user.Role;

            // Debug output
            System.Diagnostics.Debug.WriteLine($"Plagiarism Score: {overallScore}%");
            foreach (var match in studentMatches)
            {
                System.Diagnostics.Debug.WriteLine($"Match with {match.StudentName}: {match.Similarity}%");
            }

            if (studentMatches.Any())
            {
                var topMatch = studentMatches.First();
                TempData["Success"] = $"Plagiarism check complete. Score: {overallScore:F1}% - Top match: {topMatch.StudentName} ({topMatch.Similarity:F1}%)";
            }
            else
            {
                TempData["Success"] = $"Plagiarism check complete. Score: {overallScore:F1}% - No matches found.";
            }

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Create(int assignmentId)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Student")
                return RedirectToAction("Login", "Account");

            var assignment = await _context.Assignments
                .Include(a => a.Class)
                .FirstOrDefaultAsync(a => a.Id == assignmentId);

            if (assignment == null) return NotFound();

            var existing = await _context.Submissions
                .FirstOrDefaultAsync(s => s.AssignmentId == assignmentId && s.StudentId == user.Id);

            if (existing != null)
            {
                TempData["Error"] = "You have already submitted this assignment.";
                return RedirectToAction("ViewAssignment", "Assignment", new { id = assignmentId });
            }

            ViewBag.Assignment = assignment;
            ViewBag.UserName = user.Name;
            ViewBag.UserRole = user.Role;
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(int assignmentId, IFormFile file)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Student")
                return RedirectToAction("Login", "Account");

            if (file == null || file.Length == 0)
            {
                TempData["Error"] = "Please select a file to upload.";
                return RedirectToAction("Create", new { assignmentId });
            }

            try
            {
                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "submissions");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                string uniqueFileName = Guid.NewGuid() + "_" + file.FileName;
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var fs = new FileStream(filePath, FileMode.Create))
                    await file.CopyToAsync(fs);

                var submission = new Submission
                {
                    AssignmentId = assignmentId,
                    StudentId = user.Id,
                    FileName = file.FileName,
                    FilePath = "/submissions/" + uniqueFileName,
                    SubmittedAt = DateTime.Now,
                    PlagiarismScore = 0
                };

                _context.Submissions.Add(submission);
                await _context.SaveChangesAsync();

                var assignment = await _context.Assignments.FindAsync(assignmentId);
                Thread notificationThread = new Thread(() =>
                {
                    try
                    {
                        using (var scope = HttpContext.RequestServices.CreateScope())
                        {
                            var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
                            if (notificationService != null && assignment != null)
                            {
                                notificationService.AddNotification(
                                    assignment.TeacherId,
                                    "New Assignment Submission",
                                    $"{user.Name} has submitted '{assignment.Title}'",
                                    $"/Assignment/ViewAssignment/{assignmentId}"
                                );
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Notification error: {ex.Message}");
                    }
                });
                notificationThread.IsBackground = true;
                notificationThread.Start();

                TempData["Success"] = "Assignment submitted successfully!";
                return RedirectToAction("ViewAssignment", "Assignment", new { id = assignmentId });
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error: " + ex.Message;
                return RedirectToAction("Create", new { assignmentId });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Grade(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
                return RedirectToAction("Login", "Account");

            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .Include(s => s.Student)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission == null) return NotFound();

            ViewBag.UserName = user.Name;
            ViewBag.UserRole = user.Role;
            return View(submission);
        }

        [HttpPost]
        public async Task<IActionResult> Grade(int id, double grade, string feedback)
        {
            var user = _authService.GetCurrentUser();
            if (user == null || user.Role != "Teacher")
                return RedirectToAction("Login", "Account");

            var submission = await _context.Submissions
                .Include(s => s.Student)
                .Include(s => s.Assignment)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission != null)
            {
                submission.Grade = grade;
                submission.Feedback = feedback;
                await _context.SaveChangesAsync();

                try
                {
                    var notificationService = HttpContext.RequestServices.GetService<INotificationService>();
                    if (notificationService != null)
                    {
                        notificationService.AddNotification(
                            submission.StudentId,
                            "Your Assignment Has Been Graded",
                            $"You received {grade}/{submission.Assignment?.MaxMarks} on '{submission.Assignment?.Title}'",
                            $"/Assignment/ViewAssignment/{submission.AssignmentId}"
                        );
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Notification error: {ex.Message}");
                }

                TempData["Success"] = $"Grade {grade} saved successfully!";
            }

            return RedirectToAction("ViewAssignment", "Assignment", new { id = submission?.AssignmentId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null)
                return RedirectToAction("Login", "Account");

            var submission = await _context.Submissions
                .Include(s => s.Assignment)
                .Include(s => s.Student)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (submission == null) return NotFound();

            if (user.Role == "Student" && submission.StudentId != user.Id)
                return Unauthorized();

            ViewBag.UserName = user.Name;
            ViewBag.UserRole = user.Role;
            return View(submission);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = _authService.GetCurrentUser();
            if (user == null)
                return RedirectToAction("Login", "Account");

            var submission = await _context.Submissions.FindAsync(id);
            if (submission != null)
            {
                var filePath = Path.Combine(_webHostEnvironment.WebRootPath, submission.FilePath.TrimStart('/'));
                if (System.IO.File.Exists(filePath))
                    System.IO.File.Delete(filePath);

                _context.Submissions.Remove(submission);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Submission deleted successfully!";
            }

            return RedirectToAction("ViewAssignment", "Assignment", new { id = submission?.AssignmentId });
        }

        [HttpGet]
        public IActionResult ViewFile(int id)
        {
            var submission = _context.Submissions.Find(id);
            if (submission == null)
                return Content("Submission not found");

            var fullPath = Path.Combine(_webHostEnvironment.WebRootPath, submission.FilePath.TrimStart('/'));
            if (!System.IO.File.Exists(fullPath))
                return Content($"File not found at: {fullPath}");

            var contentType = submission.FileName.EndsWith(".pdf") ? "application/pdf" : "application/octet-stream";
            Response.Headers["Content-Disposition"] = $"inline; filename=\"{submission.FileName}\"";
            var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read);
            return new FileStreamResult(stream, contentType);
        }
    }
}