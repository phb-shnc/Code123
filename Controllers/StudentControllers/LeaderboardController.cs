using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Code123.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student,Admin")]
    public class LeaderboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LeaderboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string period = "weekly")
        {
            // Get the current Philippine date and time.
            DateTime philippineTime = DateTime.UtcNow.AddHours(8);

            // Calculate the start of the current week (Monday).
            int daysSinceMonday =
                ((int)philippineTime.DayOfWeek + 6) % 7;

            DateTime weekStart = philippineTime.Date
                .AddDays(-daysSinceMonday);

            DateTime nextWeekStart = weekStart.AddDays(7);

            // Convert Philippine dates to UTC for database queries.
            DateTime weekStartUtc = weekStart.AddHours(-8);
            DateTime nextWeekStartUtc = nextWeekStart.AddHours(-8);

            // Retrieve students only, excluding Admin accounts.
            var students = _context.Users
                .AsNoTracking()
                .Where(user =>
                    user.UserRoles.Any(ur =>
                        ur.Role.RoleName == "Student") &&
                    !user.UserRoles.Any(ur =>
                        ur.Role.RoleName == "Admin"));

            // Calculate weekly rankings.
            var weeklyRankings = await students
                .Select(user => new StudentLeaderboardEntryViewModel
                {
                    Name = user.Name,
                    Username = user.Username,

                    Points = _context.StudentPointHistory
                        .Where(history =>
                            history.UserId == user.Id &&
                            history.EarnedAt >= weekStartUtc &&
                            history.EarnedAt < nextWeekStartUtc)
                        .Sum(history => (int?)history.Points) ?? 0
                })
                .OrderByDescending(student => student.Points)
                .ThenBy(student => student.Name)
                .ToListAsync();

            // Calculate all-time rankings.
            var allTimeRankings = await students
                .Select(user => new StudentLeaderboardEntryViewModel
                {
                    Name = user.Name,
                    Username = user.Username,

                    Points = _context.StudentPointHistory
                        .Where(history => history.UserId == user.Id)
                        .Sum(history => (int?)history.Points) ?? 0
                })
                .OrderByDescending(student => student.Points)
                .ThenBy(student => student.Name)
                .ToListAsync();

            // Assign ranking positions.
            for (int i = 0; i < weeklyRankings.Count; i++)
            {
                weeklyRankings[i].Rank = i + 1;
            }

            for (int i = 0; i < allTimeRankings.Count; i++)
            {
                allTimeRankings[i].Rank = i + 1;
            }

            var model = new StudentLeaderboardViewModel
            {
                SelectedPeriod = period == "all-time"
                    ? "all-time"
                    : "weekly",

                WeekStart = weekStart,
                WeekEnd = nextWeekStart.AddDays(-1),

                WeeklyRankings = weeklyRankings,
                AllTimeRankings = allTimeRankings
            };

            return View(
                "~/Views/Student/Leaderboard/Index.cshtml",
                model
            );
        }
    }
}