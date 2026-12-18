using Code123.Models;
using NUnit.Framework;
using System.ComponentModel.DataAnnotations;

namespace Code123.Tests.Models
{
    [TestFixture]
    public class LessonModelTests
    {
        // Helper used to validate a LessonModel.
        private static List<ValidationResult> ValidateModel(
            LessonModel lesson)
        {
            var results = new List<ValidationResult>();

            var context = new ValidationContext(lesson);

            Validator.TryValidateObject(
                lesson,
                context,
                results,
                validateAllProperties: true
            );

            return results;
        }

        // Test 1: A lesson with valid information should pass.
        [Test]
        public void LessonModel_ShouldBeValid_WhenAllFieldsAreCorrect()
        {
            // Arrange
            var lesson = new LessonModel
            {
                UnitId = 1,
                Title = "Introduction to C#",
                Content = "Welcome to your first lesson."
            };

            // Act
            var results = ValidateModel(lesson);

            // Assert
            Assert.That(results, Is.Empty);
        }

        // Test 2: UnitId must be greater than zero.
        [Test]
        public void LessonModel_ShouldBeInvalid_WhenUnitIdIsZero()
        {
            // Arrange
            var lesson = new LessonModel
            {
                UnitId = 0,
                Title = "Introduction to C#",
                Content = "Lesson content."
            };

            // Act
            var results = ValidateModel(lesson);

            // Assert
            Assert.That(
                results.Any(r =>
                    r.MemberNames.Contains(nameof(LessonModel.UnitId))),
                Is.True
            );
        }

        // Test 3: Title cannot be empty.
        [Test]
        public void LessonModel_ShouldBeInvalid_WhenTitleIsEmpty()
        {
            // Arrange
            var lesson = new LessonModel
            {
                UnitId = 1,
                Title = "",
                Content = "Lesson content."
            };

            // Act
            var results = ValidateModel(lesson);

            // Assert
            Assert.That(
                results.Any(r =>
                    r.MemberNames.Contains(nameof(LessonModel.Title))),
                Is.True
            );
        }

        // Test 4: Title cannot exceed 100 characters.
        [Test]
        public void LessonModel_ShouldBeInvalid_WhenTitleExceeds100Characters()
        {
            // Arrange
            var lesson = new LessonModel
            {
                UnitId = 1,
                Title = new string('A', 101),
                Content = "Lesson content."
            };

            // Act
            var results = ValidateModel(lesson);

            // Assert
            Assert.That(
                results.Any(r =>
                    r.MemberNames.Contains(nameof(LessonModel.Title))),
                Is.True
            );
        }

        // Test 5: Content cannot be empty.
        [Test]
        public void LessonModel_ShouldBeInvalid_WhenContentIsEmpty()
        {
            // Arrange
            var lesson = new LessonModel
            {
                UnitId = 1,
                Title = "Introduction to C#",
                Content = ""
            };

            // Act
            var results = ValidateModel(lesson);

            // Assert
            Assert.That(
                results.Any(r =>
                    r.MemberNames.Contains(nameof(LessonModel.Content))),
                Is.True
            );
        }

        // Test 6: Content cannot exceed 50,000 characters.
        [Test]
        public void LessonModel_ShouldBeInvalid_WhenContentExceeds50000Characters()
        {
            // Arrange
            var lesson = new LessonModel
            {
                UnitId = 1,
                Title = "Introduction to C#",
                Content = new string('A', 50001)
            };

            // Act
            var results = ValidateModel(lesson);

            // Assert
            Assert.That(
                results.Any(r =>
                    r.MemberNames.Contains(nameof(LessonModel.Content))),
                Is.True
            );
        }
    }
}
