using Code123.Controllers;
using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Code123.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class ExerciseQuestionsController(ApplicationDbContext context)
    : CrudController<ExerciseQuestionModel>(context)
{
    protected override string DisplayName => "Exercise question";

    protected override bool UseModalForInvalid => true;

    protected override IQueryable<ExerciseQuestionModel> GetQuery()
    {
        IQueryable<ExerciseQuestionModel> query = DbSet.AsNoTracking()
            .Include(q => q.LessonsModel)
                .ThenInclude(l => l!.UnitsModel)
                    .ThenInclude(u => u!.LearningPathsModel);

        if (int.TryParse(Request.Query["lessonId"], out int lessonId)
            && lessonId > 0)
        {
            query = query.Where(q => q.LessonId == lessonId);
        }

        return query
            .OrderBy(q => q.LessonId)
            .ThenBy(q => q.Id);
    }

    protected override async Task PopulateLookupsAsync(
        ExerciseQuestionModel model)
    {
        var lessons = await Context.Lessons
            .AsNoTracking()
            .Include(l => l.UnitsModel)
                .ThenInclude(u => u!.LearningPathsModel)
            .OrderBy(l => l.UnitsModel!.LearningPathId)
            .ThenBy(l => l.UnitId)
            .ThenBy(l => l.Id)
            .ToListAsync();

        var lessonOptions = lessons.Select(lesson => new SelectListItem
        {
            Value = lesson.Id.ToString(),
            Text = $"{lesson.UnitsModel?.LearningPathsModel?.Title ?? "Unknown"} / " +
                   $"{lesson.UnitsModel?.Title ?? "Unknown"} / {lesson.Title}"
        }).ToList();

        ViewData["LessonId"] = new SelectList(
            lessonOptions,
            "Value",
            "Text",
            model.LessonId);
    }

    protected override async Task ValidateAsync(
        ExerciseQuestionModel model,
        int? id)
    {
        if (model.QuestionType == "FillInTheBlanks")
        {
            model.CorrectAnswer = string.Empty;
            model.Options = "[]";
        }
        else if (model.QuestionType == "MultipleChoice")
        {
            model.CodeSnippet = string.Empty;
            model.BlankAnswers = "[]";
        }

        if (!await Context.Lessons.AnyAsync(l => l.Id == model.LessonId))
        {
            ModelState.AddModelError(
                nameof(ExerciseQuestionModel.LessonId),
                "Selected lesson does not exist.");
        }
    }

    protected override void Apply(
        ExerciseQuestionModel existing,
        ExerciseQuestionModel model)
    {
        existing.LessonId = model.LessonId;
        existing.QuestionType = model.QuestionType;
        existing.QuestionText = model.QuestionText;
        existing.Options = model.Options;
        existing.CorrectAnswer = model.CorrectAnswer;
        existing.CodeSnippet = model.CodeSnippet;
        existing.BlankAnswers = model.BlankAnswers;
    }

    [HttpGet]
    public override async Task<IActionResult> Index()
    {
        await PopulateLookupsAsync(new ExerciseQuestionModel());

        if (int.TryParse(
            Request.Query["lessonId"],
            out int lessonId) &&
            lessonId > 0)
        {
            var selectedLesson = await Context.Lessons
                .AsNoTracking()
                .Include(l => l.UnitsModel)
                    .ThenInclude(u => u!.LearningPathsModel)
                .Where(l => l.Id == lessonId)
                .Select(l => new
                {
                    l.Id,
                    l.Title,
                    UnitTitle = l.UnitsModel != null
                        ? l.UnitsModel.Title
                        : "Unknown Unit",
                    LearningPathTitle =
                        l.UnitsModel != null &&
                        l.UnitsModel.LearningPathsModel != null
                            ? l.UnitsModel.LearningPathsModel.Title
                            : "Unknown Learning Path"
                })
                .FirstOrDefaultAsync();

            if (selectedLesson != null)
            {
                ViewBag.SelectedLessonId = selectedLesson.Id;
                ViewBag.SelectedLessonTitle = selectedLesson.Title;
                ViewBag.SelectedUnitTitle = selectedLesson.UnitTitle;
                ViewBag.SelectedLearningPathTitle =
                    selectedLesson.LearningPathTitle;
            }
        }

        return await base.Index();
    }
}

