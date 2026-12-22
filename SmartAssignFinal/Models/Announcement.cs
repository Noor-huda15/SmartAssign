using System.ComponentModel.DataAnnotations;

namespace SmartAssignFinal.Models
{
    public class Announcement
    {
        [Key]
        public int Id { get; set; }
        public int ClassId { get; set; }
        public int TeacherId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}