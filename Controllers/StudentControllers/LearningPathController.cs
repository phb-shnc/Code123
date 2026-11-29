using System.Security.Claims;
using System.Text.Json;
using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Code123.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student,Admin")]
    public class LearningPathController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LearningPathController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Display published learning paths.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var learningPaths = await _context.LearningPaths
                .AsNoTracking()
                .Where(path => path.Status == "Published")
                .OrderBy(path => path.DisplayOrder)
                .ThenBy(path => path.Title)
                .ToListAsync();

            return View(
                "~/Views/Student/LearningPath/Index.cshtml",
                learningPaths
            );
        }

        // Display lessons belonging to a selected learning path.
        [HttpGet]
        public async Task<IActionResult> Lessons(int id)
        {
            var learningPath = await _context.LearningPaths
                .AsNoTracking()
                .FirstOrDefaultAsync(path =>
                    path.Id == id && path.Status == "Published");

            if (learningPath == null)
                return NotFound();

            // Identify the currently logged-in account.
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

            // Retrieve and order all lessons in this learning path.
            var lessons = await _context.Lessons
                .AsNoTracking()
                .Where(lesson =>
                    lesson.UnitsModel != null &&
                    lesson.UnitsModel.LearningPathId == id)
                .OrderBy(lesson => lesson.UnitsModel!.OrderIndex)
                .ThenBy(lesson => lesson.Id)
                .Select(lesson => new StudentLessonItemViewModel
                {
                    LessonId = lesson.Id,
                    LessonTitle = lesson.Title,
                    UnitTitle = lesson.UnitsModel!.Title,
                    UnitOrderIndex = lesson.UnitsModel!.OrderIndex
                })
                .ToListAsync();

            var lessonIds = lessons
                .Select(lesson => lesson.LessonId)
                .ToList();

            if (lessonIds.Any())
            {
                // Get existing progress for this student and these lessons.
                var existingProgress = await _context.StudentProgress
                    .Where(progress =>
                        progress.UserId == userId &&
                        lessonIds.Contains(progress.LessonId))
                    .ToListAsync();

                var existingLessonIds = existingProgress
                    .Select(progress => progress.LessonId)
                    .ToHashSet();

                bool isFirstVisit = existingProgress.Count == 0;

                // Create missing progress records.
                for (int i = 0; i < lessons.Count; i++)
                {
                    var lesson = lessons[i];

                    if (existingLessonIds.Contains(lesson.LessonId))
                        continue;

                    string status =
                        isFirstVisit && i == 0
                            ? "Available"
                            : "Locked";

                    _context.StudentProgress.Add(
                        new StudentProgressModel
                        {
                            UserId = userId,
                            LessonId = lesson.LessonId,
                            Status = status,
                            HighestScore = 0
                        });
                }

                await _context.SaveChangesAsync();

                // Retrieve saved progress.
                var progressByLesson = await _context.StudentProgress
                    .AsNoTracking()
                    .Where(progress =>
                        progress.UserId == userId &&
                        lessonIds.Contains(progress.LessonId))
                    .ToDictionaryAsync(progress => progress.LessonId);

                // Attach progress information to the lesson list.
                foreach (var lesson in lessons)
                {
                    if (progressByLesson.TryGetValue(
                        lesson.LessonId, out var progress))
                    {
                        lesson.Status = progress.Status;
                        lesson.HighestScore = progress.HighestScore;
                    }
                }
            }

            var model = new StudentLessonMapViewModel
            {
                LearningPathId = learningPath.Id,
                LearningPathTitle = learningPath.Title,
                Lessons = lessons
            };

                return View(
                    "~/Views/Student/LearningPath/Lessons.cshtml",
                    model
                );
            }


        [HttpGet]
        public async Task<IActionResult> Study(int id)
        {
            // Identify the currently logged-in student.
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

            // Check whether this student can access this lesson.
            var progress = await _context.StudentProgress
                .AsNoTracking()
                .FirstOrDefaultAsync(p =>
                    p.UserId == userId &&
                    p.LessonId == id);

            if (progress == null)
                return NotFound();

            if (progress.Status != "Available" &&
                progress.Status != "Completed")
            {
                return Forbid();
            }

            // Retrieve the lesson and its parent learning path.
            var lesson = await _context.Lessons
                .AsNoTracking()
                .Where(l =>
                    l.Id == id &&
                    l.UnitsModel != null &&
                    l.UnitsModel.LearningPathsModel != null &&
                    l.UnitsModel.LearningPathsModel.Status == "Published")
                .Select(l => new StudentLessonStudyViewModel
                {
                    LessonId = l.Id,
                    LessonTitle = l.Title,
                    Content = l.Content,
                    UnitTitle = l.UnitsModel!.Title,
                    LearningPathId = l.UnitsModel!.LearningPathsModel!.Id,
                    LearningPathTitle = l.UnitsModel!.LearningPathsModel!.Title
                })
                .FirstOrDefaultAsync();

            if (lesson == null)
                return NotFound();

            // Retrieve quiz questions belonging to this lesson.
            var questions = await _context.ExerciseQuestions
                .AsNoTracking()
                .Where(q => q.LessonId == id)
                .OrderBy(q => q.Id)
                .Select(q => new
                {
                    q.Id,
                    q.QuestionText,
                    q.Options
                })
                .ToListAsync();

            // Convert the JSON options into a list of choices.
            lesson.Questions = questions.Select(q =>
            {
                List<string> options;

                try
                {
                    options = JsonSerializer.Deserialize<List<string>>(q.Options) ?? [];
                }
                catch (JsonException)
                {
                    options = [];
                }

                return new StudentQuizQuestionViewModel
                {
                    QuestionId = q.Id,
                    QuestionText = q.QuestionText,
                    Options = options
                };
            }).ToList();

            return View(
                "~/Views/Student/Lessons/Study.cshtml",
                lesson
            );
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitQuiz(
            int lessonId,
            Dictionary<int, string>? answers)
        {
            const int passingScore = 70;

            // Identify the currently logged-in student.
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

            // Retrieve the student's progress record.
            var progress = await _context.StudentProgress
                .FirstOrDefaultAsync(p =>
                    p.UserId == userId &&
                    p.LessonId == lessonId);

            if (progress == null)
                return NotFound();

            if (progress.Status != "Available" &&
                progress.Status != "Completed")
            {
                return Forbid();
            }

            // Check whether the lesson belongs to a published learning path.
            var learningPathId = await _context.Lessons
                .Where(l =>
                    l.Id == lessonId &&
                    l.UnitsModel != null &&
                    l.UnitsModel.LearningPathsModel != null &&
                    l.UnitsModel.LearningPathsModel.Status == "Published")
                .Select(l => (int?)l.UnitsModel!.LearningPathId)
                .FirstOrDefaultAsync();

            if (learningPathId == null)
                return NotFound();

            // Retrieve the quiz questions and correct answers.
            var questions = await _context.ExerciseQuestions
                .AsNoTracking()
                .Where(q => q.LessonId == lessonId)
                .Select(q => new
                {
                    q.Id,
                    q.CorrectAnswer,
                    q.Options
                })
                .ToListAsync();

            if (!questions.Any())
            {
                TempData["QuizResult"] = "This lesson does not have any quiz questions yet.";

                return RedirectToAction(nameof(Study), new { id = lessonId });
            }

            // Check whether the student answered every question.
            if (answers == null ||
                answers.Count != questions.Count ||
                questions.Any(q => !answers.ContainsKey(q.Id)))
            {
                TempData["QuizResult"] = "Please answer all quiz questions before submitting.";

                return RedirectToAction(nameof(Study), new { id = lessonId });
            }

            // Check the answers and calculate the score.
            int correctCount = 0;

            foreach (var question in questions)
            {
                string selectedAnswer = answers[question.Id];

                List<string> options;

                try
                {
                    options = JsonSerializer.Deserialize<List<string>>(
                        question.Options) ?? [];
                }
                catch (JsonException)
                {
                    TempData["QuizResult"] = "There is a problem with this quiz's answer choices.";

                    return RedirectToAction(nameof(Study), new { id = lessonId });
                }

                // Make sure the submitted answer is one of the actual choices.
                if (!options.Contains(selectedAnswer))
                {
                    TempData["QuizResult"] = "Invalid answer submitted. Please try again.";

                    return RedirectToAction(nameof(Study), new { id = lessonId });
                }

                if (selectedAnswer == question.CorrectAnswer)
                {
                    correctCount++;
                }
            }

            int score = (int)Math.Round(
                correctCount * 100.0 / questions.Count);

            // Save the student's highest score.
            progress.HighestScore = Math.Max(
                progress.HighestScore,
                score);

            // Check whether the student passed.
            if (score >= passingScore)
            {
                progress.Status = "Completed";
                progress.CompletedAt ??= DateTime.UtcNow;

                // Retrieve all lessons in the same learning path.
                var lessonIds = await _context.Lessons
                    .Where(l =>
                        l.UnitsModel != null &&
                        l.UnitsModel.LearningPathId == learningPathId.Value)
                    .OrderBy(l => l.UnitsModel!.OrderIndex)
                    .ThenBy(l => l.Id)
                    .Select(l => l.Id)
                    .ToListAsync();

                // Find the next lesson in sequence.
                int currentIndex = lessonIds.IndexOf(lessonId);

                if (currentIndex >= 0 &&
                    currentIndex + 1 < lessonIds.Count)
                {
                    int nextLessonId = lessonIds[currentIndex + 1];

                    var nextProgress = await _context.StudentProgress
                        .FirstOrDefaultAsync(p =>
                            p.UserId == userId &&
                            p.LessonId == nextLessonId);

                    if (nextProgress == null)
                    {
                        _context.StudentProgress.Add(
                            new StudentProgressModel
                            {
                                UserId = userId,
                                LessonId = nextLessonId,
                                Status = "Available",
                                HighestScore = 0
                            });
                    }
                    else if (nextProgress.Status == "Locked")
                    {
                        nextProgress.Status = "Available";
                    }

                    TempData["QuizResult"] =
                        $"You passed with {score}%! The next lesson is now unlocked.";
                }
                else
                {
                    TempData["QuizResult"] =
                        $"You passed with {score}%! You completed the final lesson in this learning path.";
                }
            }
            else
            {
                TempData["QuizResult"] =
                    $"You scored {score}%. You need at least {passingScore}% to pass. You can try again.";
            }

            // Save the progress changes.
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Study), new { id = lessonId });
        }

    }
}
