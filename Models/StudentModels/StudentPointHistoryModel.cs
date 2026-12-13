using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Code123.Models
{
    public class StudentPointHistoryModel : IEntity
    {
        [BindNever]
        public int Id { get; set; }

        public int UserId { get; set; }

        public int LessonId { get; set; }

        [Range(1, 1000000)]
        public int Points { get; set; }

        [Required]
        [StringLength(20)]
        public string ActivityType { get; set; } = string.Empty;

        public DateTime EarnedAt { get; set; } = DateTime.UtcNow;

        [BindNever, ValidateNever]
        public User? User { get; set; }

        [BindNever, ValidateNever]
        public LessonModel? Lesson { get; set; }
    }
}