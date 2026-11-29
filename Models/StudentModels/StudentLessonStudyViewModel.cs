namespace Code123.Models
{
    public class StudentLessonStudyViewModel
    {
        public int LessonId { get; set; }

        public int LearningPathId { get; set; }

        public string LearningPathTitle { get; set; } = string.Empty;

        public string UnitTitle { get; set; } = string.Empty;

        public string LessonTitle { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;

        public List<StudentQuizQuestionViewModel> Questions { get; set; } = [];
    }

    public class StudentQuizQuestionViewModel
    {
        public int QuestionId { get; set; }

        public string QuestionText { get; set; } = string.Empty;

        public List<string> Options { get; set; } = [];
    }
}