using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Code123.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class LearningPathsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private const string V = "~/Views/Admin/LearningPath/";

        public LearningPathsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Retrieve all learning paths for the index page.
        private async Task<List<LearningPathListItemViewModel>>
            GetLearningPathsAsync()
        {
            return await _context.LearningPaths
                .AsNoTracking()
                .OrderBy(path => path.DisplayOrder)
                .ThenBy(path => path.Title)
                .Select(path => new LearningPathListItemViewModel
                {
                    Id = path.Id,
                    Title = path.Title,
                    Description = path.Description,
                    Level = path.Level,
                    Status = path.Status,
                    DisplayOrder = path.DisplayOrder,

                    UnitCount = path.UnitsModel.Count(),

                    LessonCount = path.UnitsModel
                        .SelectMany(unit => unit.LessonsModel)
                        .Count(),

                    StudentCount = null
                })
                .ToListAsync();
        }

        // Display all learning paths.
        public async Task<IActionResult> Index(bool create = false)
        {
            ViewBag.OpenModal = create;
            ViewBag.ModalIsEdit = false;

            var paths = await GetLearningPathsAsync();

            return View(V + "Index.cshtml", paths);
        }

        // Open the create modal.
        [HttpGet]
        public IActionResult Create()
        {
            return RedirectToAction(nameof(Index), new { create = true });
        }

        // Open the learning paths page.
        [HttpGet]
        public IActionResult Edit(int id)
        {
            return RedirectToAction(nameof(Index));
        }

        // Create or update a learning path.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(LearningPathFormModel model)
        {
            // Return to the same index view when validation fails.
            if (!ModelState.IsValid)
            {
                return await ReturnToIndexWithModal(model);
            }

            LearningPathModel? path;

            if (model.Id == 0)
            {
                path = new LearningPathModel();

                _context.LearningPaths.Add(path);
            }
            else
            {
                path = await _context.LearningPaths.FindAsync(model.Id);

                if (path == null)
                    return NotFound();
            }

            path.Title = model.Title;
            path.Description = model.Description;
            path.Level = model.Level;
            path.Status = model.Status;
            path.DisplayOrder = model.DisplayOrder;

            try
            {
                await _context.SaveChangesAsync();

                TempData["Success"] = model.Id == 0
                    ? "Learning path created successfully."
                    : "Learning path updated successfully.";
            }
            catch (DbUpdateException)
            {
                // Keep the entered values and display the error in the modal.
                ModelState.AddModelError(
                    string.Empty,
                    "The learning path could not be saved. Please check your information and try again."
                );

                return await ReturnToIndexWithModal(model);
            }

            // Redirect only after a successful save.
            return RedirectToAction(nameof(Index));
        }

        // Return the index page with the create/edit modal open.
        private async Task<IActionResult> ReturnToIndexWithModal(
            LearningPathFormModel model)
        {
            ViewBag.OpenModal = true;
            ViewBag.ModalIsEdit = model.Id != 0;

            var paths = await GetLearningPathsAsync();

            return View(V + "Index.cshtml", paths);
        }

        // Delete a learning path.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var path = await _context.LearningPaths.FindAsync(id);

            if (path == null)
                return NotFound();

            bool hasUnits = await _context.Units
                .AnyAsync(unit => unit.LearningPathId == id);

            if (hasUnits)
            {
                TempData["Error"] =
                    "This learning path cannot be deleted because it still contains units.";

                return RedirectToAction(nameof(Index));
            }

            _context.LearningPaths.Remove(path);

            try
            {
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Learning path deleted successfully.";
            }
            catch (DbUpdateException)
            {
                TempData["Error"] =
                    "The learning path could not be deleted.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
