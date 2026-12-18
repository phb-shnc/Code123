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
        public int QuestionCount { get; set; }
    }

    public class StudentQuizQuestionViewModel
    {
        public int QuestionId { get; set; }
        public string QuestionType { get; set; } = "MultipleChoice";
        public string QuestionText { get; set; } = string.Empty;
        public List<string> Options { get; set; } = [];
        public string CodeSnippet { get; set; } = string.Empty;
    }

    public class StudentQuizPageViewModel
    {
        public int LessonId { get; set; }
        public int LearningPathId { get; set; }
        public string LearningPathTitle { get; set; } = string.Empty;
        public string UnitTitle { get; set; } = string.Empty;
        public string LessonTitle { get; set; } = string.Empty;
        public int QuestionId { get; set; }
        public string QuestionType { get; set; } = "MultipleChoice";
        public string QuestionText { get; set; } = string.Empty;
        public List<string> Options { get; set; } = [];
        public string CodeSnippet { get; set; } = string.Empty;
        public int QuestionIndex { get; set; }
        public int TotalQuestions { get; set; }
        public string? SelectedAnswer { get; set; }
        public List<string> SelectedBlankAnswers { get; set; } = [];
        public bool IsAnswerChecked { get; set; }
        public bool IsCorrect { get; set; }
        public string? CorrectAnswer { get; set; }
        public List<string> CorrectBlankAnswers { get; set; } = [];
    }

    public class StudentQuizResultViewModel
    {
        public int LessonId { get; set; }
        public int LearningPathId { get; set; }
        public string LearningPathTitle { get; set; } = string.Empty;
        public string UnitTitle { get; set; } = string.Empty;
        public string LessonTitle { get; set; } = string.Empty;
        public int Score { get; set; }
        public int CorrectCount { get; set; }
        public int IncorrectCount { get; set; }
        public int TotalQuestions { get; set; }
        public int PassingScore { get; set; } = 70;
        public bool Passed { get; set; }
        public int PointsEarned { get; set; }
        public string PointsMessage { get; set; } = string.Empty;
        public string ProgressMessage { get; set; } = string.Empty;
    }
}
