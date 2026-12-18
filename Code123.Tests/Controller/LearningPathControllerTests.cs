using Code123.Areas.Student.Controllers;
using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using System.Diagnostics.CodeAnalysis;

namespace Code123.Tests.Controllers
{
    [TestFixture]
    public class LearningPathControllerTests
    {
        private ApplicationDbContext _context = null!;
        private LearningPathController _controller = null!;

        [SetUp]
        public async Task Setup()
        {
            // Arrange: Create a separate in-memory database.
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _context = new ApplicationDbContext(options);

            // Create a test student.
            var student = new User
            {
                Id = 1,
                Name = "Test Student",
                Username = "teststudent",
                Email = "teststudent@example.com",
                PasswordHash = "test-hash"
            };

            // Create a published learning path.
            var learningPath = new LearningPathModel
            {
                Id = 1,
                Title = "Introduction to C#",
                Description = "Learn the basics of C#.",
                Level = "Beginner",
                Status = "Published",
                DisplayOrder = 1
            };

            _context.Users.Add(student);
            _context.LearningPaths.Add(learningPath);

            await _context.SaveChangesAsync();

            // Create the controller.
            _controller = new LearningPathController(_context);

            // Simulate an authenticated student.
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, "1"),
                new Claim(ClaimTypes.Role, "Student")
            };

            var identity = new ClaimsIdentity(claims, "TestAuth");

            var user = new ClaimsPrincipal(identity);

            var httpContext = new DefaultHttpContext { User = user };
            httpContext.Session = new TestSession();

            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = httpContext
            };

            _controller.TempData = new TempDataDictionary(
                httpContext,
                new TestTempDataProvider());
        }

        [Test]
        public async Task Lessons_ShouldMakeFirstLessonAvailable_AndOtherLessonsLocked()
        {
            await AddEnrollmentAndLessons();

            var result = await _controller.Lessons(1);

            Assert.That(result, Is.InstanceOf<ViewResult>());

            var progress = await _context.StudentProgress
                .Where(p => p.UserId == 1)
                .OrderBy(p => p.LessonId)
                .ToListAsync();

            Assert.That(progress, Has.Count.EqualTo(3));
            Assert.That(progress[0].Status, Is.EqualTo("Available"));
            Assert.That(progress[1].Status, Is.EqualTo("Locked"));
            Assert.That(progress[2].Status, Is.EqualTo("Locked"));
        }

        [Test]
        public async Task Lessons_ShouldKeepCompletedLesson_AndUnlockNextLesson()
        {
            await AddEnrollmentAndLessons();

            _context.StudentProgress.Add(new StudentProgressModel
            {
                UserId = 1,
                LessonId = 1,
                Status = "Completed",
                HighestScore = 100,
                CompletedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            var result = await _controller.Lessons(1);

            Assert.That(result, Is.InstanceOf<ViewResult>());

            var progress = await _context.StudentProgress
                .Where(p => p.UserId == 1)
                .OrderBy(p => p.LessonId)
                .ToListAsync();

            Assert.That(progress, Has.Count.EqualTo(3));
            Assert.That(progress[0].Status, Is.EqualTo("Completed"));
            Assert.That(progress[1].Status, Is.EqualTo("Available"));
            Assert.That(progress[2].Status, Is.EqualTo("Locked"));
        }

        private async Task AddEnrollmentAndLessons()
        {
            _context.StudentLearningPathEnrollments.Add(
                new StudentLearningPathEnrollmentModel
                {
                    UserId = 1,
                    LearningPathId = 1,
                    EnrolledAt = DateTime.UtcNow
                });

            _context.Units.Add(new UnitModel
            {
                Id = 1,
                LearningPathId = 1,
                Title = "C# Basics",
                OrderIndex = 1
            });

            _context.Lessons.AddRange(
                new LessonModel
                {
                    Id = 1,
                    UnitId = 1,
                    Title = "Introduction",
                    Content = "Introduction to C#."
                },
                new LessonModel
                {
                    Id = 2,
                    UnitId = 1,
                    Title = "Variables",
                    Content = "Learning about variables."
                },
                new LessonModel
                {
                    Id = 3,
                    UnitId = 1,
                    Title = "Data Types",
                    Content = "Learning about data types."
                }
            );

            await _context.SaveChangesAsync();
        }

        private async Task AddStudyData(string? status)
        {
            _context.Units.Add(new UnitModel
            {
                Id = 1,
                LearningPathId = 1,
                Title = "C# Basics",
                OrderIndex = 1
            });

            _context.Lessons.Add(new LessonModel
            {
                Id = 1,
                UnitId = 1,
                Title = "Introduction",
                Content = "<p>Introduction to C#.</p>"
            });

            if (status != null)
            {
                _context.StudentProgress.Add(new StudentProgressModel
                {
                    UserId = 1,
                    LessonId = 1,
                    Status = status,
                    HighestScore = 0
                });
            }

            await _context.SaveChangesAsync();
        }

        [TestCase("Available")]
        [TestCase("Completed")]
        public async Task Study_ShouldReturnView_WhenLessonIsAccessible(string status)
        {
            await AddStudyData(status);

            var result = await _controller.Study(1);

            Assert.That(result, Is.InstanceOf<ViewResult>());
        }

        [Test]
        public async Task Study_ShouldReturnForbid_WhenLessonIsLocked()
        {
            await AddStudyData("Locked");

            var result = await _controller.Study(1);

            Assert.That(result, Is.InstanceOf<ForbidResult>());
        }

        [Test]
        public async Task Study_ShouldReturnNotFound_WhenProgressDoesNotExist()
        {
            await AddStudyData(null);

            var result = await _controller.Study(1);

            Assert.That(result, Is.InstanceOf<NotFoundResult>());
        }

        private async Task AddQuizData(int correctAnswerCount)
        {
            _context.Units.Add(new UnitModel
            {
                Id = 1,
                LearningPathId = 1,
                Title = "C# Basics",
                OrderIndex = 1
            });

            _context.Lessons.Add(new LessonModel
            {
                Id = 1,
                UnitId = 1,
                Title = "Introduction",
                Content = "Introduction to C#."
            });

            _context.StudentProgress.Add(new StudentProgressModel
            {
                UserId = 1,
                LessonId = 1,
                Status = "Available",
                HighestScore = 0
            });

            var answers = new Dictionary<int, string>();
            var checkedQuestions = new List<int>();

            for (int i = 1; i <= 10; i++)
            {
                _context.ExerciseQuestions.Add(new ExerciseQuestionModel
                {
                    Id = i,
                    LessonId = 1,
                    QuestionType = "MultipleChoice",
                    QuestionText = $"Question {i}",
                    Options = JsonSerializer.Serialize(new[] { "A", "B" }),
                    CorrectAnswer = "A"
                });

                answers[i] = i <= correctAnswerCount ? "A" : "B";
                checkedQuestions.Add(i);
            }

            await _context.SaveChangesAsync();

            _controller.HttpContext.Session.SetString(
                "QuizAnswers:1:1",
                JsonSerializer.Serialize(answers)
            );

            _controller.HttpContext.Session.SetString(
                "QuizChecked:1:1",
                JsonSerializer.Serialize(checkedQuestions)
            );
        }

        [Test]
        public async Task AnswerQuestion_ShouldCompleteLessonAndAward100Points_WhenStudentPasses()
        {
            await AddQuizData(7);

            var result = await _controller.AnswerQuestion(
                1, 9, null, null, "submit");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var progress = await _context.StudentProgress
                .FirstAsync(p => p.UserId == 1 && p.LessonId == 1);

            Assert.That(progress.Status, Is.EqualTo("Completed"));
            Assert.That(progress.HighestScore, Is.EqualTo(70));
            Assert.That(progress.CompletedAt, Is.Not.Null);

            var points = await _context.StudentPointHistory
                .Where(p => p.UserId == 1 && p.LessonId == 1)
                .ToListAsync();

            Assert.That(points, Has.Count.EqualTo(1));
            Assert.That(points[0].Points, Is.EqualTo(100));
            Assert.That(points[0].ActivityType, Is.EqualTo("Completed"));
        }

        [Test]
        public async Task AnswerQuestion_ShouldNotCompleteLessonOrAwardPoints_WhenStudentFails()
        {
            await AddQuizData(6);

            var result = await _controller.AnswerQuestion(
                1, 9, null, null, "submit");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var progress = await _context.StudentProgress
                .FirstAsync(p => p.UserId == 1 && p.LessonId == 1);

            Assert.That(progress.Status, Is.EqualTo("Available"));
            Assert.That(progress.HighestScore, Is.EqualTo(60));
            Assert.That(progress.CompletedAt, Is.Null);

            var pointsCount = await _context.StudentPointHistory.CountAsync();

            Assert.That(pointsCount, Is.EqualTo(0));
        }

        [Test]
        public async Task AnswerQuestion_ShouldAward20Points_WhenCompletedLessonIsReviewed()
        {
            await AddQuizData(10);

            var progress = await _context.StudentProgress
                .FirstAsync(p => p.UserId == 1 && p.LessonId == 1);

            progress.Status = "Completed";
            progress.CompletedAt = DateTime.UtcNow.AddDays(-1);

            await _context.SaveChangesAsync();

            var result = await _controller.AnswerQuestion(
                1, 9, null, null, "submit");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var points = await _context.StudentPointHistory
                .Where(p => p.UserId == 1 && p.LessonId == 1)
                .ToListAsync();

            Assert.That(points, Has.Count.EqualTo(1));
            Assert.That(points[0].Points, Is.EqualTo(20));
            Assert.That(points[0].ActivityType, Is.EqualTo("Reviewed"));
        }

        [Test]
        public async Task AnswerQuestion_ShouldNotAwardAdditionalReviewPoints_WhenAlreadyReviewedToday()
        {
            await AddQuizData(10);

            var progress = await _context.StudentProgress
                .FirstAsync(p => p.UserId == 1 && p.LessonId == 1);

            progress.Status = "Completed";
            progress.CompletedAt = DateTime.UtcNow.AddDays(-1);

            _context.StudentPointHistory.Add(new StudentPointHistoryModel
            {
                UserId = 1,
                LessonId = 1,
                Points = 20,
                ActivityType = "Reviewed",
                EarnedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            var result = await _controller.AnswerQuestion(
                1, 9, null, null, "submit");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var points = await _context.StudentPointHistory
                .Where(p => p.UserId == 1 && p.LessonId == 1)
                .ToListAsync();

            Assert.That(points, Has.Count.EqualTo(1));
            Assert.That(points[0].Points, Is.EqualTo(20));
            Assert.That(points[0].ActivityType, Is.EqualTo("Reviewed"));
        }

        private async Task AddSingleQuestionData()
        {
            _context.Units.Add(new UnitModel
            {
                Id = 1,
                LearningPathId = 1,
                Title = "C# Basics",
                OrderIndex = 1
            });

            _context.Lessons.Add(new LessonModel
            {
                Id = 1,
                UnitId = 1,
                Title = "Introduction",
                Content = "Introduction to C#."
            });

            _context.StudentProgress.Add(new StudentProgressModel
            {
                UserId = 1,
                LessonId = 1,
                Status = "Available",
                HighestScore = 0
            });

            _context.ExerciseQuestions.Add(new ExerciseQuestionModel
            {
                Id = 1,
                LessonId = 1,
                QuestionType = "MultipleChoice",
                QuestionText = "What is the correct answer?",
                Options = JsonSerializer.Serialize(new[] { "A", "B" }),
                CorrectAnswer = "A"
            });

            await _context.SaveChangesAsync();
        }

        [Test]
        public async Task AnswerQuestion_ShouldRejectEmptyAnswer_WhenCheckingQuestion()
        {
            await AddSingleQuestionData();

            var result = await _controller.AnswerQuestion(
                1, 0, null, null, "check");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());
            Assert.That(
                ((RedirectToActionResult)result).ActionName,
                Is.EqualTo("Question"));

            Assert.That(
                _controller.TempData["QuizMessage"],
                Is.EqualTo("Please select an answer before continuing."));
        }

        [Test]
        public async Task AnswerQuestion_ShouldRejectInvalidOption_WhenCheckingQuestion()
        {
            await AddSingleQuestionData();

            var result = await _controller.AnswerQuestion(
                1, 0, "C", null, "check");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            Assert.That(
                _controller.TempData["QuizMessage"],
                Is.EqualTo("Invalid answer. Please select one of the available options."));

            Assert.That(
                _controller.HttpContext.Session.TryGetValue(
                    "QuizAnswers:1:1", out _),
                Is.False);
        }

        [Test]
        public async Task AnswerQuestion_ShouldNotAdvance_WhenAnswerIsNotChecked()
        {
            await AddSingleQuestionData();

            var result = await _controller.AnswerQuestion(
                1, 0, null, null, "next");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ActionName, Is.EqualTo("Question"));
            Assert.That(redirect.RouteValues!["questionIndex"], Is.EqualTo(0));

            Assert.That(
                _controller.TempData["QuizMessage"],
                Is.EqualTo("Please submit your answer before proceeding."));
        }

        private sealed class TestTempDataProvider : ITempDataProvider
        {
            public IDictionary<string, object> LoadTempData(HttpContext context)
            {
                return new Dictionary<string, object>();
            }

            public void SaveTempData(
                HttpContext context,
                IDictionary<string, object> values)
            {
            }
        }
        private async Task AddTwoQuestionData()
        {
            await AddSingleQuestionData();

            _context.ExerciseQuestions.Add(new ExerciseQuestionModel
            {
                Id = 2,
                LessonId = 1,
                QuestionType = "MultipleChoice",
                QuestionText = "What is the second answer?",
                Options = JsonSerializer.Serialize(new[] { "C", "D" }),
                CorrectAnswer = "C"
            });

            await _context.SaveChangesAsync();
        }

        [Test]
        public async Task AnswerQuestion_ShouldNavigateToPreviousQuestion()
        {
            await AddTwoQuestionData();

            var result = await _controller.AnswerQuestion(
                1, 1, null, null, "previous");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ActionName, Is.EqualTo("Question"));
            Assert.That(redirect.RouteValues!["lessonId"], Is.EqualTo(1));
            Assert.That(redirect.RouteValues["questionIndex"], Is.EqualTo(0));
        }

        [Test]
        public async Task AnswerQuestion_ShouldNotChangeAnswer_WhenAlreadyChecked()
        {
            await AddTwoQuestionData();

            // Save the original answer and mark the question as checked.
            _controller.HttpContext.Session.SetString(
                "QuizAnswers:1:1",
                JsonSerializer.Serialize(new Dictionary<int, string>
                {
            { 1, "A" }
                }));

            _controller.HttpContext.Session.SetString(
                "QuizChecked:1:1",
                JsonSerializer.Serialize(new List<int> { 1 }));

            // Attempt to change the answer from A to B.
            var result = await _controller.AnswerQuestion(
                1, 0, "B", null, "check");

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ActionName, Is.EqualTo("Question"));
            Assert.That(redirect.RouteValues!["questionIndex"], Is.EqualTo(0));

            // Verify that the original answer remains A.
            var savedAnswers = JsonSerializer.Deserialize<Dictionary<int, string>>(
                _controller.HttpContext.Session.GetString("QuizAnswers:1:1")!);

            Assert.That(savedAnswers![1], Is.EqualTo("A"));
        }

        [Test]
        public async Task Question_ShouldPreventSkippingUnansweredQuestions()
        {
            await AddTwoQuestionData();

            // Try to open the second question without answering the first.
            var result = await _controller.Question(1, 1);

            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var redirect = (RedirectToActionResult)result;

            Assert.That(redirect.ActionName, Is.EqualTo("Question"));
            Assert.That(redirect.RouteValues!["lessonId"], Is.EqualTo(1));
            Assert.That(redirect.RouteValues["questionIndex"], Is.EqualTo(0));

            Assert.That(
                _controller.TempData["QuizMessage"],
                Is.EqualTo("Please answer and submit the current question first."));
        }

        [TearDown]
        public void Cleanup()
        {
            _controller.Dispose();
            _context.Dispose();
        }

        // Test 1: A student can enroll in a published learning path.
        [Test]
        public async Task Enroll_ShouldCreateEnrollment_WhenPathIsPublished()
        {
            // Arrange
            int learningPathId = 1;

            // Act
            var result = await _controller.Enroll(learningPathId);

            // Assert
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var enrollment = await _context.StudentLearningPathEnrollments
                .FirstOrDefaultAsync(e =>
                    e.UserId == 1 &&
                    e.LearningPathId == learningPathId);

            Assert.That(enrollment, Is.Not.Null);
        }

        // Test 2: A student cannot enroll in an unpublished learning path.
        [Test]
        public async Task Enroll_ShouldReturnNotFound_WhenPathIsNotPublished()
        {
            // Arrange
            var learningPath = await _context.LearningPaths.FindAsync(1);

            learningPath!.Status = "Draft";

            await _context.SaveChangesAsync();

            // Act
            var result = await _controller.Enroll(1);

            // Assert
            Assert.That(result, Is.InstanceOf<NotFoundResult>());

            var enrollmentCount = await _context.StudentLearningPathEnrollments
                .CountAsync();

            Assert.That(enrollmentCount, Is.EqualTo(0));
        }

        // Test 3: A student cannot enroll in the same path twice.
        [Test]
        public async Task Enroll_ShouldNotCreateDuplicate_WhenAlreadyEnrolled()
        {
            // Arrange
            _context.StudentLearningPathEnrollments.Add(
                new StudentLearningPathEnrollmentModel
                {
                    UserId = 1,
                    LearningPathId = 1,
                    EnrolledAt = DateTime.UtcNow
                });

            await _context.SaveChangesAsync();

            // Act
            var result = await _controller.Enroll(1);

            // Assert
            Assert.That(result, Is.InstanceOf<RedirectToActionResult>());

            var enrollmentCount = await _context.StudentLearningPathEnrollments
                .CountAsync();

            Assert.That(enrollmentCount, Is.EqualTo(1));
        }

        private sealed class TestSession : ISession
        {
            private readonly Dictionary<string, byte[]> _storage = new();

            public bool IsAvailable => true;

            public string Id { get; } = Guid.NewGuid().ToString();

            public IEnumerable<string> Keys => _storage.Keys;

            public void Clear()
            {
                _storage.Clear();
            }

            public Task CommitAsync(CancellationToken cancellationToken = default)
            {
                return Task.CompletedTask;
            }

            public Task LoadAsync(CancellationToken cancellationToken = default)
            {
                return Task.CompletedTask;
            }

            public void Remove(string key)
            {
                _storage.Remove(key);
            }

            public void Set(string key, byte[] value)
            {
                _storage[key] = value;
            }

            public bool TryGetValue(string key, [NotNullWhen(true)] out byte[]? value)
            {
                return _storage.TryGetValue(key, out value);
            }
        }
    }
}
