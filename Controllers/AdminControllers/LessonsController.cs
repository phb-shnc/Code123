using Code123.Controllers;
using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using System.IO;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Code123.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class LessonsController(
    ApplicationDbContext context,
    IWebHostEnvironment environment)
    : CrudController<LessonModel>(context)
{
    protected override string DisplayName => "Lesson";

    // Reopen the modal when Create or Edit validation fails.
    protected override bool UseModalForInvalid => true;

    protected override IQueryable<LessonModel> GetQuery()
    {
        IQueryable<LessonModel> query = DbSet.AsNoTracking()
            .Include(l => l.UnitsModel)
                .ThenInclude(u => u!.LearningPathsModel)
            .Include(l => l.ExerciseQuestions);

        // Filter lessons by the selected Unit.
        if (int.TryParse(Request.Query["unitId"], out int unitId)
            && unitId > 0)
        {
            query = query.Where(l => l.UnitId == unitId);
        }

        return query
            .OrderBy(l => l.UnitId)
            .ThenBy(l => l.Id);
    }

    protected override async Task PopulateLookupsAsync(LessonModel model)
    {
        var units = await Context.Units
            .AsNoTracking()
            .Include(u => u.LearningPathsModel)
            .OrderBy(u => u.LearningPathId)
            .ThenBy(u => u.OrderIndex)
            .ToListAsync();

        var unitOptions = units.Select(unit => new SelectListItem
        {
            Value = unit.Id.ToString(),
            Text = $"{unit.LearningPathsModel?.Title ?? "Unknown"} / {unit.Title}"
        }).ToList();

        ViewData["UnitId"] = new SelectList(
            unitOptions,
            "Value",
            "Text",
            model.UnitId);
    }

    protected override async Task ValidateAsync(
        LessonModel model,
        int? id)
    {
        if (!await Context.Units.AnyAsync(u => u.Id == model.UnitId))
        {
            ModelState.AddModelError(
                nameof(LessonModel.UnitId),
                "Selected Unit does not exist.");
        }
    }

    protected override void Apply(
        LessonModel existing,
        LessonModel model)
    {
        existing.UnitId = model.UnitId;
        existing.Title = model.Title;
        existing.Content = model.Content;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadImage(IFormFile? image)
    {
        const long maxFileSize = 5 * 1024 * 1024;

        // Make sure an image was provided.
        if (image == null || image.Length == 0)
        {
            return BadRequest(new
            {
                error = "Please select an image."
            });
        }

        // Check the file size.
        if (image.Length > maxFileSize)
        {
            return BadRequest(new
            {
                error = "Image must not exceed 5 MB."
            });
        }

        // Check the file extension.
        string extension = Path.GetExtension(image.FileName)
            .ToLowerInvariant();

        if (extension is not ".jpg"
            and not ".jpeg"
            and not ".png"
            and not ".webp")
        {
            return BadRequest(new
            {
                error = "Only JPG, PNG, and WebP images are allowed."
            });
        }

        // Read the uploaded file.
        await using var memoryStream = new MemoryStream();

        await image.CopyToAsync(memoryStream);

        byte[] fileBytes = memoryStream.ToArray();

        // Check the actual image file signature.
        bool isJpeg =
            fileBytes.Length >= 3 &&
            fileBytes[0] == 0xFF &&
            fileBytes[1] == 0xD8 &&
            fileBytes[2] == 0xFF;

        bool isPng =
            fileBytes.Length >= 8 &&
            fileBytes[0] == 0x89 &&
            fileBytes[1] == 0x50 &&
            fileBytes[2] == 0x4E &&
            fileBytes[3] == 0x47 &&
            fileBytes[4] == 0x0D &&
            fileBytes[5] == 0x0A &&
            fileBytes[6] == 0x1A &&
            fileBytes[7] == 0x0A;

        bool isWebp =
            fileBytes.Length >= 12 &&
            fileBytes[0] == (byte)'R' &&
            fileBytes[1] == (byte)'I' &&
            fileBytes[2] == (byte)'F' &&
            fileBytes[3] == (byte)'F' &&
            fileBytes[8] == (byte)'W' &&
            fileBytes[9] == (byte)'E' &&
            fileBytes[10] == (byte)'B' &&
            fileBytes[11] == (byte)'P';

        bool validImage =
            (isJpeg && (extension == ".jpg" || extension == ".jpeg")) ||
            (isPng && extension == ".png") ||
            (isWebp && extension == ".webp");

        if (!validImage)
        {
            return BadRequest(new
            {
                error = "The uploaded file is not a valid image."
            });
        }

        // Locate the wwwroot folder.
        string webRootPath = environment.WebRootPath;

        if (string.IsNullOrWhiteSpace(webRootPath))
        {
            webRootPath = Path.Combine(
                environment.ContentRootPath,
                "wwwroot"
            );
        }

        // Create the image upload folder.
        string uploadFolder = Path.Combine(
            webRootPath,
            "uploads",
            "lessons"
        );

        Directory.CreateDirectory(uploadFolder);

        // Generate a unique filename.
        string fileName = $"{Guid.NewGuid():N}{extension}";

        string filePath = Path.Combine(
            uploadFolder,
            fileName
        );

        // Save the image.
        await System.IO.File.WriteAllBytesAsync(
            filePath,
            fileBytes
        );

        // Return the image URL to the browser.
        return Ok(new
        {
            url = $"{Request.PathBase}/uploads/lessons/{fileName}"
        });
    }

    [HttpGet]
    public override async Task<IActionResult> Index()
    {
        await PopulateLookupsAsync(new LessonModel());

        // Check whether a specific Unit was selected.
        if (int.TryParse(
            Request.Query["unitId"],
            out int unitId) &&
            unitId > 0)
        {
            var selectedUnit = await Context.Units
                .AsNoTracking()
                .Include(u => u.LearningPathsModel)
                .Where(u => u.Id == unitId)
                .Select(u => new
                {
                    u.Id,
                    u.Title,
                    LearningPathTitle =
                        u.LearningPathsModel != null
                            ? u.LearningPathsModel.Title
                            : "Unknown Learning Path"
                })
                .FirstOrDefaultAsync();

            if (selectedUnit != null)
            {
                ViewBag.SelectedUnitId = selectedUnit.Id;
                ViewBag.SelectedUnitTitle = selectedUnit.Title;
                ViewBag.SelectedLearningPathTitle =
                    selectedUnit.LearningPathTitle;
            }
        }

        return await base.Index();
    }
}