using System.Security.Claims;
using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Code123.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student,Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Identify the currently logged-in student.
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

            // Retrieve only published learning paths that the student has enrolled in.
            var learningPaths = await _context.StudentLearningPathEnrollments
                .AsNoTracking()
                .Where(e => e.UserId == userId && e.LearningPath!.Status == "Published")
                .OrderBy(e => e.LearningPath!.DisplayOrder)
                .ThenBy(e => e.LearningPath!.Title)
                .Select(e => new StudentDashboardLearningPathViewModel
                {
                    LearningPathId = e.LearningPath!.Id,
                    Title = e.LearningPath.Title,
                    Level = e.LearningPath.Level,

                    TotalLessons = e.LearningPath.UnitsModel
                        .SelectMany(unit => unit.LessonsModel)
                        .Count(),

                    CompletedLessons = e.LearningPath.UnitsModel
                        .SelectMany(unit => unit.LessonsModel)
                        .Count(lesson =>
                            lesson.StudentProgress.Any(progress =>
                                progress.UserId == userId &&
                                progress.Status == "Completed")),

                    AvailableLessons = e.LearningPath.UnitsModel
                        .SelectMany(unit => unit.LessonsModel)
                        .Count(lesson =>
                            !lesson.StudentProgress.Any(progress =>
                                progress.UserId == userId &&
                                progress.Status == "Completed"))
                })
                .ToListAsync();

            // Retrieve total points earned from StudentPointHistory.
            var points = await _context.StudentPointHistory
                .AsNoTracking()
                .Where(ph => ph.UserId == userId)
                .SumAsync(ph => (int?)ph.Points) ?? 0;

            var totalLessonCount = learningPaths
                .Sum(path => path.TotalLessons);

            // Prepare the dashboard information.
            var model = new StudentDashboardViewModel
            {
                PublishedLearningPathCount = learningPaths.Count,

                CompletedLessonCount = learningPaths
                    .Sum(path => path.CompletedLessons),

                AvailableLessonCount = learningPaths
                    .Sum(path => path.AvailableLessons),

                TotalLessonCount = totalLessonCount,

                Points = points,

                LearningPaths = learningPaths
            };

            return View(
                "~/Views/Student/Dashboard/Index.cshtml",
                model
            );
        }
    }
}