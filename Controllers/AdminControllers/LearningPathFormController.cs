using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Code123.Controllers
{
    // Preview controller for admin learning-path templates.
    // Redirects /admin/dashboard to the real Admin Dashboard Index view so MVC
    // does not search for a non-existent Views/LearningPathForm/Dashboard.cshtml file.
    [Route("admin")]
    [Authorize(Roles = "Admin")]
    public class LearningPathFormController : Controller
    {
        [HttpGet("dashboard")]
        public IActionResult Dashboard() =>
            RedirectToAction("Index", "Dashboard", new { area = "Admin" });

        [HttpGet("learning-paths")]
        public IActionResult LearningPaths() => View("List");

        [HttpGet("learning-paths/create")]
        public IActionResult Create() => View("Form", new LearningPathFormModel());

        [HttpGet("learning-paths/edit/{id:int}")]
        public IActionResult Edit(int id) =>
            View("Form", new LearningPathFormModel { Id = id, Title = "Web development basics", Level = "Beginner", Status = "Published" });

        [HttpPost("learning-paths/save")]
        [ValidateAntiForgeryToken]
        public IActionResult Save(LearningPathFormModel model)
        {
            if (!ModelState.IsValid)
                return View("Form", model);          // shows the error banner + field messages

            TempData["Success"] = "Learning path saved.";   // shows the success banner
            return RedirectToAction(nameof(LearningPaths));
        }

        [HttpPost("learning-paths/delete/{id:int}")]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            TempData["Success"] = "Learning path deleted.";
            return RedirectToAction(nameof(LearningPaths));
        }
    }
}