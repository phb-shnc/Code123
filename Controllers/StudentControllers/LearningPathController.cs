using System.Security.Claims;
using System.Text.Json;
using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Ganss.Xss;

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


        // Display lessons belonging to a selected learning path.
        [HttpGet]
        public async Task<IActionResult> Lessons(int id)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

            // Verify that the student is enrolled in this learning path.
            bool isEnrolled = await _context.StudentLearningPathEnrollments
                .AnyAsync(e => e.UserId == userId && e.LearningPathId == id);

            if (!isEnrolled)
            {
                TempData["Message"] = "You must enroll in this learning path before accessing its lessons.";
                return RedirectToAction(nameof(Index));
            }

            var learningPath = await _context.LearningPaths
                .AsNoTracking()
                .FirstOrDefaultAsync(path =>
                    path.Id == id && path.Status == "Published");

            if (learningPath == null)
                return NotFound();

            // Retrieve lessons using the current unit order.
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
                // Retrieve existing progress records for this student.
                var existingProgress = await _context.StudentProgress
                    .Where(progress =>
                        progress.UserId == userId &&
                        lessonIds.Contains(progress.LessonId))
                    .ToListAsync();

                var progressByLesson = existingProgress
                    .ToDictionary(progress => progress.LessonId);

                // Keep a snapshot of the original statuses.
                // This prevents newly unlocked lessons from automatically
                // unlocking every following lesson during this request.
                var originalStatusByLesson = existingProgress
                    .ToDictionary(
                        progress => progress.LessonId,
                        progress => progress.Status
                    );

                for (int i = 0; i < lessons.Count; i++)
                {
                    var lesson = lessons[i];

                    // The first lesson in the current order must be available.
                    bool shouldBeAvailable = i == 0;

                    // Check whether the previous lesson was already available
                    // or completed before the current order was evaluated.
                    if (!shouldBeAvailable && i > 0)
                    {
                        int previousLessonId = lessons[i - 1].LessonId;

                        if (originalStatusByLesson.TryGetValue(
                            previousLessonId, out var previousStatus) &&
                            (previousStatus == "Completed" ||
                             previousStatus == "Available"))
                        {
                            shouldBeAvailable = true;
                        }
                    }

                    // Also check whether a later lesson was already unlocked
                    // or completed. This preserves access to existing progress
                    // when previously progressed lessons change positions.
                    if (!shouldBeAvailable)
                    {
                        for (int j = i + 1; j < lessons.Count; j++)
                        {
                            int nextLessonId = lessons[j].LessonId;

                            if (originalStatusByLesson.TryGetValue(
                                nextLessonId, out var nextStatus) &&
                                (nextStatus == "Completed" ||
                                 nextStatus == "Available"))
                            {
                                shouldBeAvailable = true;
                                break;
                            }
                        }
                    }

                    // Update existing records without resetting student progress.
                    if (progressByLesson.TryGetValue(
                        lesson.LessonId, out var existingRecord))
                    {
                        // Only promote Locked lessons.
                        // Never downgrade Available or Completed lessons.
                        if (existingRecord.Status == "Locked" &&
                            shouldBeAvailable)
                        {
                            existingRecord.Status = "Available";
                        }

                        continue;
                    }

                    // Create progress records for newly added lessons.
                    _context.StudentProgress.Add(
                        new StudentProgressModel
                        {
                            UserId = userId,
                            LessonId = lesson.LessonId,
                            Status = shouldBeAvailable ? "Available" : "Locked",
                            HighestScore = 0
                        });
                }

                await _context.SaveChangesAsync();

                // Retrieve the updated progress records.
                var refreshedProgressByLesson = await _context.StudentProgress
                    .AsNoTracking()
                    .Where(progress =>
                        progress.UserId == userId &&
                        lessonIds.Contains(progress.LessonId))
                    .ToDictionaryAsync(progress => progress.LessonId);

                // Attach progress information to the lesson map.
                foreach (var lesson in lessons)
                {
                    if (refreshedProgressByLesson.TryGetValue(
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

        // Enroll a student in a learning path.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int id)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

            var learningPath = await _context.LearningPaths
                .AsNoTracking()
                .FirstOrDefaultAsync(path => path.Id == id && path.Status == "Published");

            if (learningPath == null)
                return NotFound();

            bool alreadyEnrolled = await _context.StudentLearningPathEnrollments
                .AnyAsync(e => e.UserId == userId && e.LearningPathId == id);

            if (!alreadyEnrolled)
            {
                _context.StudentLearningPathEnrollments.Add(
                    new StudentLearningPathEnrollmentModel
                    {
                        UserId = userId,
                        LearningPathId = id,
                        EnrolledAt = DateTime.UtcNow
                    });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Lessons), new { id });
        }

        // Display the lesson content only.
        [HttpGet]
        public async Task<IActionResult> Study(int id)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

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
                    LearningPathId = l.UnitsModel!.LearningPathId,
                    LearningPathTitle = l.UnitsModel!.LearningPathsModel!.Title
                })
                .FirstOrDefaultAsync();

            if (lesson == null)
                return NotFound();

            // Sanitize lesson HTML before displaying it to students.
            var sanitizer = new HtmlSanitizer();

            // Preserve Quill's formatting and code-block attributes.
            sanitizer.AllowedAttributes.Add("class");
            sanitizer.AllowedAttributes.Add("data-list");
            sanitizer.AllowedAttributes.Add("data-language");
            sanitizer.AllowedAttributes.Add("spellcheck");
            sanitizer.AllowedAttributes.Add("contenteditable");

            lesson.Content = sanitizer.Sanitize(lesson.Content);

            lesson.QuestionCount = await _context.ExerciseQuestions
                .CountAsync(q => q.LessonId == id);

            return View(
                "~/Views/Student/Lessons/Study.cshtml",
                lesson
            );
        }

        // Display the student's quiz result.
        [HttpGet]
        public IActionResult Result(int lessonId)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

            string? savedResult = HttpContext.Session.GetString(
                GetQuizResultSessionKey(userId, lessonId)
            );

            if (string.IsNullOrWhiteSpace(savedResult))
                return NotFound();

            StudentQuizResultViewModel? model;

            try
            {
                model = JsonSerializer.Deserialize<StudentQuizResultViewModel>(
                    savedResult
                );
            }
            catch (JsonException)
            {
                return NotFound();
            }

            if (model == null || model.LessonId != lessonId)
                return NotFound();

            return View(
                "~/Views/Student/Lessons/Result.cshtml",
                model
            );
        }

        // Display one quiz question at a time.
        [HttpGet]
        public async Task<IActionResult> Question(
            int lessonId,
            int questionIndex = 0)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

            var progress = await _context.StudentProgress
                .AsNoTracking()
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

            var lesson = await _context.Lessons
                .AsNoTracking()
                .Where(l =>
                    l.Id == lessonId &&
                    l.UnitsModel != null &&
                    l.UnitsModel.LearningPathsModel != null &&
                    l.UnitsModel.LearningPathsModel.Status == "Published")
                .Select(l => new
                {
                    l.Id,
                    LessonTitle = l.Title,
                    UnitTitle = l.UnitsModel!.Title,
                    LearningPathId = l.UnitsModel!.LearningPathId,
                    LearningPathTitle = l.UnitsModel!.LearningPathsModel!.Title
                })
                .FirstOrDefaultAsync();

            if (lesson == null)
                return NotFound();

            // Retrieve the quiz questions.
            var questions = await _context.ExerciseQuestions
                .AsNoTracking()
                .Where(q => q.LessonId == lessonId)
                .OrderBy(q => q.Id)
                .Select(q => new
                {
                    q.Id,
                    q.QuestionType,
                    q.QuestionText,
                    q.Options,
                    q.CorrectAnswer,
                    q.CodeSnippet,
                    q.BlankAnswers
                })
                .ToListAsync();

            if (!questions.Any())
            {
                TempData["QuizResult"] =
                    "This lesson does not have any quiz questions yet.";

                return RedirectToAction(nameof(Study), new { id = lessonId });
            }

            if (questionIndex < 0 || questionIndex >= questions.Count)
                return NotFound();

            // Retrieve saved answers and checked questions.
            var answers = GetQuizAnswers(userId, lessonId);
            var checkedQuestions = GetCheckedQuestions(userId, lessonId);

            // Prevent students from skipping unanswered questions.
            int firstUncheckedIndex = questions.FindIndex(q =>
                !checkedQuestions.Contains(q.Id));

            if (firstUncheckedIndex >= 0 &&
                questionIndex > firstUncheckedIndex)
            {
                TempData["QuizMessage"] =
                    "Please answer and submit the current question first.";

                return RedirectToAction(
                    nameof(Question),
                    new
                    {
                        lessonId,
                        questionIndex = firstUncheckedIndex
                    }
                );
            }

            var currentQuestion = questions[questionIndex];

            answers.TryGetValue(
                currentQuestion.Id,
                out string? selectedAnswer);

            bool isChecked = checkedQuestions.Contains(currentQuestion.Id);

            var selectedBlankAnswers = isChecked &&
                currentQuestion.QuestionType == "FillInTheBlanks" &&
                !string.IsNullOrWhiteSpace(selectedAnswer)
                    ? DeserializeOptions(selectedAnswer)
                    : [];

            var correctBlankAnswers = isChecked &&
                currentQuestion.QuestionType == "FillInTheBlanks"
                    ? DeserializeOptions(currentQuestion.BlankAnswers)
                    : [];

            bool isCorrect = isChecked &&
                (currentQuestion.QuestionType == "FillInTheBlanks"
                    ? selectedBlankAnswers.SequenceEqual(
                        correctBlankAnswers,
                        StringComparer.Ordinal)
                    : selectedAnswer == currentQuestion.CorrectAnswer);

            var model = new StudentQuizPageViewModel
            {
                LessonId = lesson.Id,
                LessonTitle = lesson.LessonTitle,
                UnitTitle = lesson.UnitTitle,
                LearningPathId = lesson.LearningPathId,
                LearningPathTitle = lesson.LearningPathTitle,

                QuestionId = currentQuestion.Id,
                QuestionType = currentQuestion.QuestionType,
                QuestionText = currentQuestion.QuestionText,
                Options = DeserializeOptions(currentQuestion.Options),
                CodeSnippet = currentQuestion.CodeSnippet,

                QuestionIndex = questionIndex + 1,
                TotalQuestions = questions.Count,

                SelectedAnswer = selectedAnswer,
                SelectedBlankAnswers = selectedBlankAnswers,
                IsAnswerChecked = isChecked,
                IsCorrect = isCorrect,

                CorrectAnswer = isChecked &&
                    currentQuestion.QuestionType == "MultipleChoice"
                        ? currentQuestion.CorrectAnswer
                        : null,

                CorrectBlankAnswers = isChecked &&
                    currentQuestion.QuestionType == "FillInTheBlanks"
                        ? DeserializeOptions(currentQuestion.BlankAnswers)
                        : []
            };

            // Sanitize question HTML before displaying it to students.
            var sanitizer = new HtmlSanitizer();

            // Preserve Quill's formatting and code-block attributes.
            sanitizer.AllowedAttributes.Add("class");
            sanitizer.AllowedAttributes.Add("data-list");
            sanitizer.AllowedAttributes.Add("data-language");
            sanitizer.AllowedAttributes.Add("spellcheck");
            sanitizer.AllowedAttributes.Add("contenteditable");

            model.QuestionText = sanitizer.Sanitize(model.QuestionText);

            return View(
                "~/Views/Student/Lessons/Question.cshtml",
                model
            );
        }

        // Check an answer or navigate between questions.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AnswerQuestion(
            int lessonId,
            int questionIndex,
            string? answer,
            string[]? blankAnswers,
            string navigation)
        {
            if (!int.TryParse(
                User.FindFirstValue(ClaimTypes.NameIdentifier),
                out int userId))
            {
                return Forbid();
            }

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

            var lessonInfo = await _context.Lessons
                .AsNoTracking()
                .Where(l =>
                    l.Id == lessonId &&
                    l.UnitsModel != null &&
                    l.UnitsModel.LearningPathsModel != null &&
                    l.UnitsModel.LearningPathsModel.Status == "Published")
                .Select(l => new
                {
                    LearningPathId = l.UnitsModel!.LearningPathId,
                    LearningPathTitle = l.UnitsModel!.LearningPathsModel!.Title,
                    UnitTitle = l.UnitsModel!.Title,
                    LessonTitle = l.Title
                })
                .FirstOrDefaultAsync();

                        if (lessonInfo == null)
                            return NotFound();

            // Retrieve all quiz questions and their correct answers.
            var questions = await _context.ExerciseQuestions
                .AsNoTracking()
                .Where(q => q.LessonId == lessonId)
                .OrderBy(q => q.Id)
                .Select(q => new
                {
                    q.Id,
                    q.QuestionType,
                    q.Options,
                    q.CorrectAnswer,
                    q.CodeSnippet,
                    q.BlankAnswers
                })
                .ToListAsync();

            if (!questions.Any() ||
                questionIndex < 0 ||
                questionIndex >= questions.Count)
            {
                return NotFound();
            }

            var currentQuestion = questions[questionIndex];

            var answers = GetQuizAnswers(userId, lessonId);
            var checkedQuestions = GetCheckedQuestions(userId, lessonId);

            // Previous question navigation.
            if (navigation == "previous")
            {
                return RedirectToAction(
                    nameof(Question),
                    new
                    {
                        lessonId,
                        questionIndex = Math.Max(0, questionIndex - 1)
                    }
                );
            }

            // Submit and check the current answer.
            if (navigation == "check")
            {
                if (checkedQuestions.Contains(currentQuestion.Id))
                {
                    return RedirectToAction(
                        nameof(Question),
                        new { lessonId, questionIndex });
                }

                if (currentQuestion.QuestionType == "FillInTheBlanks")
                {
                    var expectedAnswers = DeserializeOptions(
                        currentQuestion.BlankAnswers);

                    if (expectedAnswers.Count == 0 ||
                        blankAnswers is null ||
                        blankAnswers.Length != expectedAnswers.Count ||
                        blankAnswers.Any(string.IsNullOrWhiteSpace))
                    {
                        TempData["QuizMessage"] =
                            "Please fill in every blank before submitting.";

                        return RedirectToAction(
                            nameof(Question),
                            new { lessonId, questionIndex });
                    }

                    var submittedAnswers = blankAnswers
                        .Select(a => a.Trim())
                        .ToList();

                    answers[currentQuestion.Id] =
                        JsonSerializer.Serialize(submittedAnswers);
                }
                else if (currentQuestion.QuestionType == "MultipleChoice")
                {
                    if (string.IsNullOrWhiteSpace(answer))
                    {
                        TempData["QuizMessage"] =
                            "Please select an answer before continuing.";

                        return RedirectToAction(
                            nameof(Question),
                            new { lessonId, questionIndex });
                    }

                    var options = DeserializeOptions(currentQuestion.Options);

                    if (!options.Contains(answer))
                    {
                        TempData["QuizMessage"] =
                            "Invalid answer. Please select one of the available options.";

                        return RedirectToAction(
                            nameof(Question),
                            new { lessonId, questionIndex });
                    }

                    answers[currentQuestion.Id] = answer;
                }
                else
                {
                    TempData["QuizMessage"] = "Invalid question type.";

                    return RedirectToAction(
                        nameof(Question),
                        new { lessonId, questionIndex });
                }

                checkedQuestions.Add(currentQuestion.Id);

                SaveQuizAnswers(userId, lessonId, answers);
                SaveCheckedQuestions(userId, lessonId, checkedQuestions);

                return RedirectToAction(
                    nameof(Question),
                    new { lessonId, questionIndex });
            }

            // Next question navigation.
            if (navigation == "next")
            {
                if (!checkedQuestions.Contains(currentQuestion.Id))
                {
                    TempData["QuizMessage"] =
                        "Please submit your answer before proceeding.";

                    return RedirectToAction(
                        nameof(Question),
                        new { lessonId, questionIndex }
                    );
                }

                if (questionIndex >= questions.Count - 1)
                    return BadRequest();

                return RedirectToAction(
                    nameof(Question),
                    new
                    {
                        lessonId,
                        questionIndex = questionIndex + 1
                    }
                );
            }

            // Submit the complete quiz.
            if (navigation == "submit")
            {
                if (!checkedQuestions.Contains(currentQuestion.Id))
                {
                    TempData["QuizMessage"] =
                        "Please check your final answer before submitting the quiz.";

                    return RedirectToAction(
                        nameof(Question),
                        new { lessonId, questionIndex }
                    );
                }

                // Make sure every question has been answered and checked.
                var unansweredIndex = questions.FindIndex(q =>
                {
                    if (!checkedQuestions.Contains(q.Id) ||
                        !answers.TryGetValue(q.Id, out var savedAnswer))
                    {
                        return true;
                    }

                    if (q.QuestionType == "FillInTheBlanks")
                    {
                        var submittedAnswers = DeserializeOptions(savedAnswer);
                        var expectedAnswers = DeserializeOptions(q.BlankAnswers);

                        return expectedAnswers.Count == 0 ||
                               submittedAnswers.Count != expectedAnswers.Count ||
                               submittedAnswers.Any(string.IsNullOrWhiteSpace);
                    }

                    if (q.QuestionType == "MultipleChoice")
                    {
                        return !DeserializeOptions(q.Options).Contains(savedAnswer);
                    }

                    return true;
                });

                // Calculate the score.
                int correctCount = questions.Count(q =>
                {
                    if (!answers.TryGetValue(q.Id, out var savedAnswer))
                    {
                        return false;
                    }

                    if (q.QuestionType == "FillInTheBlanks")
                    {
                        var submittedAnswers = DeserializeOptions(savedAnswer)
                            .Select(a => a.Trim())
                            .ToList();

                        var expectedAnswers = DeserializeOptions(q.BlankAnswers)
                            .Select(a => a.Trim())
                            .ToList();

                        return submittedAnswers.Count == expectedAnswers.Count &&
                               submittedAnswers.SequenceEqual(
                                   expectedAnswers,
                                   StringComparer.Ordinal);
                    }

                    return q.QuestionType == "MultipleChoice" &&
                           savedAnswer == q.CorrectAnswer;
                });

                int score = (int)Math.Round(
                    correctCount * 100.0 / questions.Count);

                const int passingScore = 70;

                // Save the student's highest score.
                progress.HighestScore = Math.Max(
                    progress.HighestScore,
                    score);

                int pointsEarned = 0;
                string pointsMessage;
                string progressMessage;

                // Check whether the student passed.
                if (score >= passingScore)
                {
                    DateTime earnedAtUtc = DateTime.UtcNow;

                    // Check whether this is the student's first completion.
                    bool isFirstCompletion =
                        progress.CompletedAt == null &&
                        progress.Status != "Completed";

                    progress.Status = "Completed";
                    progress.CompletedAt ??= earnedAtUtc;

                    if (isFirstCompletion)
                    {
                        // Award 100 points for completing a lesson for the first time.
                        pointsEarned = 100;

                        _context.StudentPointHistory.Add(
                            new StudentPointHistoryModel
                            {
                                UserId = userId,
                                LessonId = lessonId,
                                Points = 100,
                                ActivityType = "Completed",
                                EarnedAt = earnedAtUtc
                            });
                    }
                    else
                    {
                        // Calculate the beginning and end of the current
                        // Philippine calendar day using UTC timestamps.
                        DateTime startOfPhilippineDayUtc =
                            earnedAtUtc.AddHours(8).Date.AddHours(-8);

                        DateTime startOfNextPhilippineDayUtc =
                            startOfPhilippineDayUtc.AddDays(1);

                        // Check whether the student already earned review
                        // points for this lesson today.
                        bool alreadyEarnedReviewPoints =
                            await _context.StudentPointHistory.AnyAsync(p =>
                                p.UserId == userId &&
                                p.LessonId == lessonId &&
                                p.ActivityType == "Reviewed" &&
                                p.EarnedAt >= startOfPhilippineDayUtc &&
                                p.EarnedAt < startOfNextPhilippineDayUtc);

                        if (!alreadyEarnedReviewPoints)
                        {
                            // Award 20 points for reviewing a completed lesson.
                            pointsEarned = 20;

                            _context.StudentPointHistory.Add(
                                new StudentPointHistoryModel
                                {
                                    UserId = userId,
                                    LessonId = lessonId,
                                    Points = 20,
                                    ActivityType = "Reviewed",
                                    EarnedAt = earnedAtUtc
                                });
                        }
                    }

                    // Retrieve all lessons in this learning path.
                    var lessonIds = await _context.Lessons
                        .Where(l =>
                            l.UnitsModel != null &&
                            l.UnitsModel.LearningPathId == lessonInfo.LearningPathId)
                        .OrderBy(l => l.UnitsModel!.OrderIndex)
                        .ThenBy(l => l.Id)
                        .Select(l => l.Id)
                        .ToListAsync();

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

                        progressMessage = "The next lesson is now unlocked.";
                    }
                    else
                    {
                        progressMessage =
                            "You completed the final lesson in this learning path.";
                    }

                    pointsMessage = pointsEarned > 0
                        ? $"You earned {pointsEarned} points!"
                        : "You have already earned review points for this lesson today.";
                }
                else
                {
                    pointsMessage = "No points were earned because you did not pass this attempt.";

                    progressMessage =
                        $"You need at least {passingScore}% to pass. Review the lesson and try again.";
                }

                // Save the progress and point-history changes.
                await _context.SaveChangesAsync();

                // Create the quiz result summary.
                var resultModel = new StudentQuizResultViewModel
                {
                    LessonId = lessonId,
                    LearningPathId = lessonInfo.LearningPathId,
                    LearningPathTitle = lessonInfo.LearningPathTitle,
                    UnitTitle = lessonInfo.UnitTitle,
                    LessonTitle = lessonInfo.LessonTitle,

                    Score = score,
                    CorrectCount = correctCount,
                    IncorrectCount = questions.Count - correctCount,
                    TotalQuestions = questions.Count,

                    PassingScore = passingScore,
                    Passed = score >= passingScore,

                    PointsEarned = pointsEarned,
                    PointsMessage = pointsMessage,
                    ProgressMessage = progressMessage
                };

                // Save the result summary in the student's Session.
                HttpContext.Session.SetString(
                    GetQuizResultSessionKey(userId, lessonId),
                    JsonSerializer.Serialize(resultModel)
                );

                // Clear the answers after submitting the complete quiz.
                ClearQuizSession(userId, lessonId);

                // Open the dedicated quiz result page.
                return RedirectToAction(
                    nameof(Result),
                    new { lessonId }
                );
            }

            return BadRequest();
        }

        // Create a unique session key for each student's quiz answers.
        private static string GetQuizSessionKey(
            int userId,
            int lessonId)
        {
            return $"QuizAnswers:{userId}:{lessonId}";
        }

        // Create a unique session key for each student's quiz result.
        private static string GetQuizResultSessionKey(
            int userId,
            int lessonId)
        {
            return $"QuizResult:{userId}:{lessonId}";
        }

        // Create a unique session key for checked questions.
        private static string GetCheckedSessionKey(
            int userId,
            int lessonId)
        {
            return $"QuizChecked:{userId}:{lessonId}";
        }

        // Retrieve saved answers.
        private Dictionary<int, string> GetQuizAnswers(
            int userId,
            int lessonId)
        {
            string? savedAnswers = HttpContext.Session.GetString(
                GetQuizSessionKey(userId, lessonId)
            );

            if (string.IsNullOrWhiteSpace(savedAnswers))
                return new Dictionary<int, string>();

            try
            {
                return JsonSerializer.Deserialize<Dictionary<int, string>>(
                    savedAnswers
                ) ?? new Dictionary<int, string>();
            }
            catch (JsonException)
            {
                return new Dictionary<int, string>();
            }
        }

        // Save selected answers.
        private void SaveQuizAnswers(
            int userId,
            int lessonId,
            Dictionary<int, string> answers)
        {
            HttpContext.Session.SetString(
                GetQuizSessionKey(userId, lessonId),
                JsonSerializer.Serialize(answers)
            );
        }

        // Retrieve the IDs of questions already checked.
        private HashSet<int> GetCheckedQuestions(
            int userId,
            int lessonId)
        {
            string? savedQuestions = HttpContext.Session.GetString(
                GetCheckedSessionKey(userId, lessonId)
            );

            if (string.IsNullOrWhiteSpace(savedQuestions))
                return new HashSet<int>();

            try
            {
                var questionIds = JsonSerializer.Deserialize<List<int>>(
                    savedQuestions
                );

                return questionIds?.ToHashSet() ?? new HashSet<int>();
            }
            catch (JsonException)
            {
                return new HashSet<int>();
            }
        }

        // Save the IDs of checked questions.
        private void SaveCheckedQuestions(
            int userId,
            int lessonId,
            HashSet<int> checkedQuestions)
        {
            HttpContext.Session.SetString(
                GetCheckedSessionKey(userId, lessonId),
                JsonSerializer.Serialize(checkedQuestions.ToList())
            );
        }

        // Clear quiz answers and checked-question records.
        private void ClearQuizSession(
            int userId,
            int lessonId)
        {
            HttpContext.Session.Remove(
                GetQuizSessionKey(userId, lessonId)
            );

            HttpContext.Session.Remove(
                GetCheckedSessionKey(userId, lessonId)
            );
        }

        // Convert JSON answer choices into a list.
        private static List<string> DeserializeOptions(string optionsJson)
        {
            try
            {
                return JsonSerializer.Deserialize<List<string>>(
                    optionsJson
                ) ?? [];
            }
            catch (JsonException)
            {
                return [];
            }
        }
    }
}
