namespace Code123.Models
{
    public class StudentLeaderboardEntryViewModel
    {
        public int Rank { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Username { get; set; } = string.Empty;

        public int Points { get; set; }
    }

    public class StudentLeaderboardViewModel
    {
        public string SelectedPeriod { get; set; } = "weekly";

        public DateTime WeekStart { get; set; }

        public DateTime WeekEnd { get; set; }

        public List<StudentLeaderboardEntryViewModel> WeeklyRankings
        { get; set; } = new();

        public List<StudentLeaderboardEntryViewModel> AllTimeRankings
        { get; set; } = new();
    }
}