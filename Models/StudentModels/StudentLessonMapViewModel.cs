
namespace Code123.Models
{
    public class StudentLessonMapViewModel
    {
        public int LearningPathId { get; set; }

        public string LearningPathTitle { get; set; } = string.Empty;

        public List<StudentLessonItemViewModel> Lessons { get; set; } = [];
    }

    public class StudentLessonItemViewModel
    {
        public int LessonId { get; set; }

        public string LessonTitle { get; set; } = string.Empty;

        public string UnitTitle { get; set; } = string.Empty;

        public int UnitOrderIndex { get; set; }

        public string Status { get; set; } = "Locked";

        public int HighestScore { get; set; }
    }
}
