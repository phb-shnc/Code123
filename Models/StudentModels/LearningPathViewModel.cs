namespace Code123.Models
{
    public class StudentLearningPathListViewModel
    {
        public List<LearningPathModel> EnrolledLearningPaths { get; set; } = [];
        public List<LearningPathModel> AvailableLearningPaths { get; set; } = [];
    }
}
