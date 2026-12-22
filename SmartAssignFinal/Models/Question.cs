using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SmartAssignFinal.Models
{
    public class Question
    {
        [Key]
        public int Id { get; set; }

        public int AssignmentId { get; set; }

        public int StudentId { get; set; }

        [Required]
        public string QuestionText { get; set; } = string.Empty;

        public string? AnswerText { get; set; }

        public DateTime AskedAt { get; set; } = DateTime.Now;

        public DateTime? AnsweredAt { get; set; }

        [ForeignKey("AssignmentId")]
        public Assignment? Assignment { get; set; }

        [ForeignKey("StudentId")]
        public User? Student { get; set; }
    }
}