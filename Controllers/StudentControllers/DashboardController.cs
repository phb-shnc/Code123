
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

            // Retrieve published learning paths and their progress.
            var learningPaths = await _context.LearningPaths
                .AsNoTracking()
                .Where(path => path.Status == "Published")
                .OrderBy(path => path.DisplayOrder)
                .ThenBy(path => path.Title)
                .Select(path => new StudentDashboardLearningPathViewModel
                {
                    LearningPathId = path.Id,
                    Title = path.Title,
                    Level = path.Level,

                    TotalLessons = path.UnitsModel
                        .SelectMany(unit => unit.LessonsModel)
                        .Count(),

                    CompletedLessons = path.UnitsModel
                        .SelectMany(unit => unit.LessonsModel)
                        .Count(lesson =>
                            lesson.StudentProgress.Any(progress =>
                                progress.UserId == userId &&
                                progress.Status == "Completed")),

                    AvailableLessons = path.UnitsModel
                        .SelectMany(unit => unit.LessonsModel)
                        .Count(lesson =>
                            lesson.StudentProgress.Any(progress =>
                                progress.UserId == userId &&
                                progress.Status == "Available"))
                })
                .ToListAsync();

            // Prepare the dashboard information.
            var model = new StudentDashboardViewModel
            {
                PublishedLearningPathCount = learningPaths.Count,

                CompletedLessonCount = learningPaths
                    .Sum(path => path.CompletedLessons),

                AvailableLessonCount = learningPaths
                    .Sum(path => path.AvailableLessons),

                LearningPaths = learningPaths
            };

            return View(
                "~/Views/Student/Dashboard/Index.cshtml",
                model
            );
        }
    }
}
