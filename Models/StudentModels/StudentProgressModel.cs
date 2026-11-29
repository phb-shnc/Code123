
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Code123.Models
{
    public class StudentProgressModel : IEntity
    {
        [BindNever]
        public int Id { get; set; }

        public int UserId { get; set; }

        public int LessonId { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Locked";

        [Range(0, 100)]
        public int HighestScore { get; set; } = 0;

        public DateTime? CompletedAt { get; set; }

        [BindNever, ValidateNever]
        public User? User { get; set; }

        [BindNever, ValidateNever]
        public LessonModel? Lesson { get; set; }
    }
}
