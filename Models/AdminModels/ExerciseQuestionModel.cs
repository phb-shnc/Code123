using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace Code123.Models;

public class ExerciseQuestionModel : IEntity, IValidatableObject
{
    [BindNever]
    public int Id { get; set; }

    [Display(Name = "Lesson")]
    [Range(1, int.MaxValue, ErrorMessage = "Select A Lesson")]
    public int LessonId { get; set; }

    [Display(Name = "Question Type")]
    [Required]
    [StringLength(30)]
    public string QuestionType { get; set; } = "MultipleChoice";

    [Display(Name = "Question")]
    [Required]
    [StringLength(50_000)]
    public string QuestionText { get; set; } = string.Empty;

    [Required]
    [StringLength(4000)]
    [ValidateNever]
    public string Options { get; set; } = "[]";

    [Display(Name = "Correct Answer")]
    [StringLength(300)]
    [ValidateNever]
    public string CorrectAnswer { get; set; } = string.Empty;

    [Display(Name = "Code Snippet")]
    [StringLength(50_000)]
    [ValidateNever]
    public string CodeSnippet { get; set; } = string.Empty;

    [Display(Name = "Blank Answers")]
    [StringLength(50_000)]
    [ValidateNever]
    public string BlankAnswers { get; set; } = "[]";

    [BindNever, ValidateNever]
    public LessonModel? LessonsModel { get; set; }

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (QuestionType == "MultipleChoice")
        {
            string[]? options = null;

            try
            {
                options = JsonSerializer.Deserialize<string[]>(Options ?? "");
            }
            catch (JsonException)
            {
            }

            if (options is null || options.Length < 2 ||
                options.Any(string.IsNullOrWhiteSpace))
            {
                yield return new ValidationResult(
                    "Options must contain at least two non-empty answers.",
                    [nameof(Options)]);
            }
            else if (string.IsNullOrWhiteSpace(CorrectAnswer))
            {
                yield return new ValidationResult(
                    "Select a correct answer.",
                    [nameof(CorrectAnswer)]);
            }
            else if (!options.Contains(CorrectAnswer))
            {
                yield return new ValidationResult(
                    "Correct answer must exactly match one of the options.",
                    [nameof(CorrectAnswer)]);
            }
        }
        else if (QuestionType == "FillInTheBlanks")
        {
            if (string.IsNullOrWhiteSpace(CodeSnippet))
            {
                yield return new ValidationResult(
                    "Enter the code snippet.",
                    [nameof(CodeSnippet)]);
            }

            int blankCount = (CodeSnippet ?? "")
                .Split("{{blank}}", StringSplitOptions.None).Length - 1;

            string[]? answers = null;

            try
            {
                answers = JsonSerializer.Deserialize<string[]>(
                    BlankAnswers ?? "");
            }
            catch (JsonException)
            {
            }

            if (blankCount < 1)
            {
                yield return new ValidationResult(
                    "The code snippet must contain at least one {{blank}} placeholder.",
                    [nameof(CodeSnippet)]);
            }

            if (answers is null || answers.Any(string.IsNullOrWhiteSpace))
            {
                yield return new ValidationResult(
                    "Provide a correct answer for every blank.",
                    [nameof(BlankAnswers)]);
            }
            else if (answers.Length != blankCount)
            {
                yield return new ValidationResult(
                    $"The code contains {blankCount} blank(s), but you provided {answers.Length} answer(s).",
                    [nameof(BlankAnswers)]);
            }
        }
        else
        {
            yield return new ValidationResult(
                "Select a valid question type.",
                [nameof(QuestionType)]);
        }
    }
}


