using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAssignFinal.Models
{
    public class Submission
    {
        [Key]
        public int Id { get; set; }
        public int AssignmentId { get; set; }
        public int StudentId { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        // CHANGED: Use double instead of int to prevent rounding errors
        public double? Grade { get; set; }

        public string? Feedback { get; set; }
        public double? PlagiarismScore { get; set; }

        [ForeignKey("AssignmentId")]
        public Assignment? Assignment { get; set; }

        [ForeignKey("StudentId")]
        public User? Student { get; set; }
    }
}