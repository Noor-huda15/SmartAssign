using System.ComponentModel.DataAnnotations;

namespace SmartAssignFinal.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public int? Semester { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}