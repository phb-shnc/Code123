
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
        int? selectedLearningPathId = null;
        int? selectedUnitId = null;

        // Find the Learning Path and Unit of the selected Lesson.
        if (model.LessonId > 0)
        {
            var selectedLesson = await Context.Lessons
                .AsNoTracking()
                .Where(l => l.Id == model.LessonId)
                .Select(l => new
                {
                    l.UnitId,
                    LearningPathId = l.UnitsModel != null
                        ? l.UnitsModel.LearningPathId
                        : (int?)null
                })
                .FirstOrDefaultAsync();

            if (selectedLesson != null)
            {
                selectedUnitId = selectedLesson.UnitId;
                selectedLearningPathId = selectedLesson.LearningPathId;
            }
        }

        // Load all Learning Paths.
        var learningPaths = await Context.LearningPaths
            .AsNoTracking()
            .OrderBy(p => p.Title)
            .ToListAsync();

        // Load Units only when a Learning Path is selected.
        var units = new List<UnitModel>();

        if (selectedLearningPathId.HasValue)
        {
            units = await Context.Units
                .AsNoTracking()
                .Where(u => u.LearningPathId == selectedLearningPathId.Value)
                .OrderBy(u => u.Id)
                .ToListAsync();
        }

        // Load Lessons only when a Unit is selected.
        var lessons = new List<LessonModel>();

        if (selectedUnitId.HasValue)
        {
            lessons = await Context.Lessons
                .AsNoTracking()
                .Where(l => l.UnitId == selectedUnitId.Value)
                .OrderBy(l => l.Id)
                .ToListAsync();
        }

        // Supply the dropdown options to the form.
        ViewData["LearningPathId"] = new SelectList(
            learningPaths,
            nameof(LearningPathModel.Id),
            nameof(LearningPathModel.Title),
            selectedLearningPathId);

        ViewData["UnitId"] = new SelectList(
            units,
            nameof(UnitModel.Id),
            nameof(UnitModel.Title),
            selectedUnitId);

        ViewData["LessonId"] = new SelectList(
            lessons,
            nameof(LessonModel.Id),
            nameof(LessonModel.Title),
            model.LessonId > 0 ? model.LessonId : null);
    }

    // Retrieve Units belonging to a selected Learning Path.
    [HttpGet]
    public async Task<IActionResult> GetUnitsByLearningPath(
        int learningPathId)
    {
        if (learningPathId <= 0)
        {
            return BadRequest();
        }

        var units = await Context.Units
            .AsNoTracking()
            .Where(u => u.LearningPathId == learningPathId)
            .OrderBy(u => u.Id)
            .Select(u => new
            {
                id = u.Id,
                title = u.Title
            })
            .ToListAsync();

        return Json(units);
    }

    // Retrieve Lessons belonging to a selected Unit.
    [HttpGet]
    public async Task<IActionResult> GetLessonsByUnit(
        int unitId)
    {
        if (unitId <= 0)
        {
            return BadRequest();
        }

        var lessons = await Context.Lessons
            .AsNoTracking()
            .Where(l => l.UnitId == unitId)
            .OrderBy(l => l.Id)
            .Select(l => new
            {
                id = l.Id,
                title = l.Title
            })
            .ToListAsync();

        return Json(lessons);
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
        int selectedLessonId = 0;

        if (int.TryParse(Request.Query["lessonId"], out int lessonId)
            && lessonId > 0)
        {
            selectedLessonId = lessonId;
        }

        await PopulateLookupsAsync(new ExerciseQuestionModel
        {
            LessonId = selectedLessonId
        });

        if (selectedLessonId > 0)
        {
            var selectedLesson = await Context.Lessons
                .AsNoTracking()
                .Include(l => l.UnitsModel)
                    .ThenInclude(u => u!.LearningPathsModel)
                .Where(l => l.Id == selectedLessonId)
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
