
using System.Security.Claims;
using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Code123.Areas.Student.Controllers
{
    [Area("Student")]
    [Authorize(Roles = "Student,Admin")]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProfileController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Existing profile page.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized();

            var user = await _context.Users
                .AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => new StudentProfileViewModel
                {
                    Name = user.Name,
                    Username = user.Username,
                    Email = user.Email,
                    CreatedAt = user.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound();

            return View("~/Views/Student/Profile/Index.cshtml", user);
        }

        // Profile information for the top navigation popup.
        [HttpGet]
        public async Task<IActionResult> Details()
        {
            var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (!int.TryParse(userIdClaim, out int userId))
                return Unauthorized();

            var user = await _context.Users
                .AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => new StudentProfileViewModel
                {
                    Name = user.Name,
                    Username = user.Username,
                    Email = user.Email,
                    CreatedAt = user.CreatedAt
                })
                .FirstOrDefaultAsync();

            if (user == null)
                return NotFound();

            return Json(new
            {
                name = user.Name,
                username = user.Username,
                email = user.Email,
                memberSince = user.CreatedAt.ToString("MMMM dd, yyyy")
            });
        }
    }
}
