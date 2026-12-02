using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace Code123.Models
{
    public class StudentLearningPathEnrollmentModel : IEntity
    {
        [BindNever]
        public int Id { get; set; }

        public int UserId { get; set; }

        public int LearningPathId { get; set; }

        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;

        [BindNever, ValidateNever]
        public User? User { get; set; }

        [BindNever, ValidateNever]
        public LearningPathModel? LearningPath { get; set; }
    }
}
