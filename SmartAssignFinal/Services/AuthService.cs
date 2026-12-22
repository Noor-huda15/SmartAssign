#nullable disable

using Microsoft.AspNetCore.Http;
using SmartAssignFinal.Data;
using SmartAssignFinal.Models;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SmartAssignFinal.Services
{
    public class AuthService : IAuthService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ApplicationDbContext _context;

        public AuthService(IHttpContextAccessor httpContextAccessor, ApplicationDbContext context)
        {
            _httpContextAccessor = httpContextAccessor;
            _context = context;
        }

        public User Login(string email, string password)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email == email && u.Password == password);
            if (user != null)
            {
                _httpContextAccessor.HttpContext?.Session.SetInt32("UserId", user.Id);
                _httpContextAccessor.HttpContext?.Session.SetString("UserRole", user.Role);
                _httpContextAccessor.HttpContext?.Session.SetString("UserName", user.Name);
            }
            return user;
        }

        public void Logout()
        {
            _httpContextAccessor.HttpContext?.Session.Clear();
        }

        public User GetCurrentUser()
        {
            var userId = _httpContextAccessor.HttpContext?.Session.GetInt32("UserId");
            if (userId.HasValue)
            {
                return _context.Users.Find(userId.Value);
            }
            return null;
        }

        public bool IsLoggedIn()
        {
            return _httpContextAccessor.HttpContext?.Session.GetInt32("UserId").HasValue ?? false;
        }

        public string GetCurrentUserRole()
        {
            return _httpContextAccessor.HttpContext?.Session.GetString("UserRole") ?? "";
        }

        public int GetCurrentUserId()
        {
            return _httpContextAccessor.HttpContext?.Session.GetInt32("UserId") ?? 0;
        }

        // PASSWORD VALIDATION METHODS
        public List<string> ValidatePassword(string password)
        {
            var errors = new List<string>();

            if (string.IsNullOrEmpty(password))
            {
                errors.Add("Password is required.");
                return errors;
            }

            if (password.Length < 8)
                errors.Add("Password must be at least 8 characters long.");

            if (!password.Any(char.IsUpper))
                errors.Add("Password must contain at least one uppercase letter (A-Z).");

            if (!password.Any(char.IsLower))
                errors.Add("Password must contain at least one lowercase letter (a-z).");

            if (!password.Any(char.IsDigit))
                errors.Add("Password must contain at least one number (0-9).");

            var specialChars = "!@#$%^&*()_+-=[]{}|;:,.<>?";
            if (!password.Any(c => specialChars.Contains(c)))
                errors.Add("Password must contain at least one special character (!@#$%^&* etc).");

            return errors;
        }

        public bool IsPasswordStrong(string password)
        {
            return ValidatePassword(password).Count == 0;
        }
    }
}