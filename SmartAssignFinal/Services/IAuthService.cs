#nullable disable

using SmartAssignFinal.Models;
using System.Collections.Generic;

namespace SmartAssignFinal.Services
{
    public interface IAuthService
    {
        User Login(string email, string password);
        void Logout();
        User GetCurrentUser();
        bool IsLoggedIn();
        string GetCurrentUserRole();
        int GetCurrentUserId();

        // Password validation methods
        List<string> ValidatePassword(string password);
        bool IsPasswordStrong(string password);
    }
}