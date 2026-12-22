using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAssignFinal.Models
{
    public class Assignment
    {
        [Key]
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime DueDate { get; set; }

        // CHANGED: Use double instead of int
        public double MaxMarks { get; set; }

        public int ClassId { get; set; }
        public int TeacherId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("ClassId")]
        public virtual Class? Class { get; set; }

        public virtual ICollection<Submission>? Submissions { get; set; }
    }
}