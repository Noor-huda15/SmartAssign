using Microsoft.AspNetCore.Mvc;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using SmartAssignFinal.Services;
using System.Text.RegularExpressions;

namespace SmartAssignFinal.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IAuthService _authService;

        public AccountController(ApplicationDbContext context, IAuthService authService)
        {
            _context = context;
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (_authService.IsLoggedIn())
            {
                return RedirectToAction("Dashboard", "Dashboard");
            }
            return View();
        }

        [HttpPost]
        public IActionResult Login(string email, string password)
        {
            var user = _authService.Login(email, password);
            if (user != null)
            {
                return RedirectToAction("Dashboard", "Dashboard");
            }
            ViewBag.Error = "Invalid email or password";
            return View();
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (_authService.IsLoggedIn())
            {
                return RedirectToAction("Dashboard", "Dashboard");
            }
            return View();
        }

        [HttpPost]
        public IActionResult Register(User model, string role)
        {
            // EMAIL VALIDATION
            var emailErrors = ValidateEmail(model.Email);
            if (emailErrors.Any())
            {
                ViewBag.Error = string.Join(" ", emailErrors);
                return View();
            }

            // Check if email already exists
            if (_context.Users.Any(u => u.Email == model.Email))
            {
                ViewBag.Error = "Email already exists";
                return View();
            }

            // PASSWORD VALIDATION
            var passwordErrors = ValidatePassword(model.Password);
            if (passwordErrors.Any())
            {
                ViewBag.Error = string.Join(" ", passwordErrors);
                return View();
            }

            model.Role = role;
            model.CreatedAt = DateTime.Now;

            _context.Users.Add(model);
            _context.SaveChanges();

            _authService.Login(model.Email, model.Password);
            return RedirectToAction("Dashboard", "Dashboard");
        }

        public IActionResult Logout()
        {
            _authService.Logout();
            return RedirectToAction("Login");
        }

        // EMAIL VALIDATION METHOD
        private List<string> ValidateEmail(string email)
        {
            var errors = new List<string>();

            if (string.IsNullOrEmpty(email))
            {
                errors.Add("Email is required.");
                return errors;
            }

            // Check for @ symbol
            if (!email.Contains("@"))
            {
                errors.Add("Email must contain '@' symbol.");
            }

            // Check for dot after @
            var atIndex = email.IndexOf('@');
            if (atIndex > 0 && atIndex + 1 < email.Length)
            {
                var domain = email.Substring(atIndex + 1);
                if (!domain.Contains("."))
                {
                    errors.Add("Email domain must contain a dot (.)");
                }
            }
            else
            {
                errors.Add("Email must have a valid domain after '@'.");
            }

            // Check for valid email format using regex
            var emailRegex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
            if (!emailRegex.IsMatch(email))
            {
                errors.Add("Please enter a valid email address (e.g., name@domain.com).");
            }

            return errors;
        }

        // PASSWORD VALIDATION METHOD
        private List<string> ValidatePassword(string password)
        {
            var errors = new List<string>();

            if (string.IsNullOrEmpty(password))
            {
                errors.Add("Password is required.");
                return errors;
            }

            // Minimum length 8 characters
            if (password.Length < 8)
                errors.Add("Password must be at least 8 characters long.");

            // At least one uppercase letter
            if (!password.Any(char.IsUpper))
                errors.Add("Password must contain at least one uppercase letter (A-Z).");

            // At least one lowercase letter
            if (!password.Any(char.IsLower))
                errors.Add("Password must contain at least one lowercase letter (a-z).");

            // At least one digit
            if (!password.Any(char.IsDigit))
                errors.Add("Password must contain at least one number (0-9).");

            // At least one special character
            var specialChars = "!@#$%^&*()_+-=[]{}|;:,.<>?";
            if (!password.Any(c => specialChars.Contains(c)))
                errors.Add("Password must contain at least one special character (!@#$%^&* etc).");

            return errors;
        }
    }
}