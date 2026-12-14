namespace Code123.Models
{
    public class StudentDashboardViewModel
    {
        public int PublishedLearningPathCount { get; set; }

        public int CompletedLessonCount { get; set; }

        public int AvailableLessonCount { get; set; }

        public int TotalLessonCount { get; set; }

        public int Points { get; set; }

        public List<StudentDashboardLearningPathViewModel> LearningPaths { get; set; } = [];
    }

    public class StudentDashboardLearningPathViewModel
    {
        public int LearningPathId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Level { get; set; } = string.Empty;

        public int TotalLessons { get; set; }

        public int CompletedLessons { get; set; }

        public int AvailableLessons { get; set; }
    }
}