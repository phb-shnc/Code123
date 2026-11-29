using Code123.Data;
using Code123.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Code123.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PasswordHasher<UserModel> _passwordHasher = new();
        private const string V = "~/Views/Admin/Users/";

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Retrieve all registered accounts and their roles.
            var registeredUsers = await _context.Users
                .AsNoTracking()
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .OrderBy(u => u.Name)
                .ToListAsync();

            // Assign each account only one display role.
            // Admin takes priority over Student.
            var users = registeredUsers.Select(user =>
            {
                var roles = user.UserRoles
                    .Where(ur => ur.Role != null)
                    .Select(ur => ur.Role.RoleName)
                    .Distinct()
                    .ToList();

                string displayRole;

                if (roles.Contains(UserRoles.Admin))
                    displayRole = UserRoles.Admin;
                else if (roles.Contains(UserRoles.Student))
                    displayRole = UserRoles.Student;
                else
                    displayRole = "Unassigned";

                return new UserModel
                {
                    Id = user.Id,
                    Name = user.Name,
                    Username = user.Username,
                    Email = user.Email,
                    Role = displayRole
                };
            }).ToList();

            return View("~/Views/Admin/Users/Index.cshtml", users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please provide valid user information.";
                return RedirectToAction(nameof(Index));
            }

            // Map incoming UserModel view data to the database User entity
            var userEntity = new User
            {
                Name = model.Name,
                Username = string.IsNullOrWhiteSpace(model.Username) ? model.Email : model.Username,
                Email = model.Email,
                PasswordHash = _passwordHasher.HashPassword(model, model.Password ?? "DefaultPassword123!")
            };

            // Find the Role entity in the database matching model.Role ("Admin" or "Student")
            var roleEntity = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleName == model.Role);

            // Link the role to the user via the UserRoles join table
            if (roleEntity != null)
            {
                userEntity.UserRoles.Add(new UserRole
                {
                    User = userEntity,
                    Role = roleEntity
                });
            }

            _context.Users.Add(userEntity);
            await _context.SaveChangesAsync();

            TempData["Success"] = "User created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var user = await _context.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            var model = new UserModel
            {
                Id = user.Id,
                Name = user.Name,
                Username = user.Username,
                Email = user.Email,
                Role = user.UserRoles.Select(ur => ur.Role.RoleName).FirstOrDefault() ?? UserRoles.Student
            };

            return View(V + "Edit.cshtml", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UserModel model)
        {
            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please provide valid user information.";
                return RedirectToAction(nameof(Index));
            }

            var userEntity = await _context.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (userEntity == null)
            {
                return NotFound();
            }

            userEntity.Name = model.Name;
            userEntity.Username = string.IsNullOrWhiteSpace(model.Username) ? model.Email : model.Username;
            userEntity.Email = model.Email;

            // Update password only if a new one is provided
            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                userEntity.PasswordHash = _passwordHasher.HashPassword(model, model.Password);
            }

            // Update Role
            userEntity.UserRoles.Clear();
            var roleEntity = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleName == model.Role);

            if (roleEntity != null)
            {
                userEntity.UserRoles.Add(new UserRole
                {
                    User = userEntity,
                    Role = roleEntity
                });
            }

            _context.Update(userEntity);
            await _context.SaveChangesAsync();

            TempData["Success"] = "User updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["Success"] = "User deleted successfully.";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}