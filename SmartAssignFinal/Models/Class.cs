using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAssignFinal.Models
{
    public class Class
    {
        [Key]
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Department { get; set; } = "CS";
        public int Semester { get; set; }
        public int TeacherId { get; set; }
        public string ClassCode { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("TeacherId")]
        public User? Teacher { get; set; }
    }
}