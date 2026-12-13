using AIFA.Data;
using AIFA.Models;
using AIFA.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AIFA.Controllers
{
    /// <summary>User, student and professor management for administrators.</summary>
    [Authorize(Roles = "Admin")]
    public class AdminUsersController : Controller
    {
        private static readonly string[] AllowedRoles = { "Student", "Professor", "Admin" };

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminUsersController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        // ================= LIST (All / Student / Professor / Admin) =================

        [HttpGet]
        public async Task<IActionResult> Index(string? role)
        {
            var filter = AllowedRoles.FirstOrDefault(r =>
                string.Equals(r, role, StringComparison.OrdinalIgnoreCase)) ?? "All";

            var rows = await (
                from u in _context.Users.AsNoTracking()
                join ur in _context.UserRoles on u.Id equals ur.UserId
                join r in _context.Roles on ur.RoleId equals r.Id
                select new AdminUserViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email ?? string.Empty,
                    Role = r.Name ?? string.Empty,
                    CreatedAt = u.CreatedAt,
                    IsActive = u.IsActive,
                    IsDemo = u.IsDemo
                }).ToListAsync();

            var model = new AdminUsersPageViewModel
            {
                RoleFilter = filter,
                StudentCount = rows.Count(r => r.Role == "Student"),
                ProfessorCount = rows.Count(r => r.Role == "Professor"),
                AdminCount = rows.Count(r => r.Role == "Admin"),
                CurrentUserId = CurrentUserId,
                Users = rows
                    .Where(r => filter == "All" || r.Role == filter)
                    .OrderByDescending(r => r.CreatedAt)
                    .ToList()
            };

            return View(model);
        }

        // ================= CREATE =================

        [HttpGet]
        public IActionResult Create(string? role)
        {
            var selected = AllowedRoles.Contains(role) ? role! : "Student";

            return View(new AdminUserFormViewModel { Role = selected });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminUserFormViewModel model)
        {
            if (!AllowedRoles.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Please choose a valid role.");

            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "A password is required for a new account.");

            if (!ModelState.IsValid)
                return View(model);

            var email = model.Email.Trim();

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = model.FullName.Trim(),
                EmailConfirmed = true,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            var create = await _userManager.CreateAsync(user, model.Password!);

            if (!create.Succeeded)
            {
                foreach (var error in create.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            var addRole = await _userManager.AddToRoleAsync(user, model.Role);

            if (!addRole.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in addRole.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            TempData["Success"] = $"{model.Role} account created for {user.FullName}.";

            return RedirectToAction(nameof(Index), new { role = model.Role });
        }

        // ================= EDIT (students and professors) =================

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault(r => r == "Student" || r == "Professor");

            if (role == null)
            {
                TempData["Error"] = "Only Student and Professor accounts can be edited here.";
                return RedirectToAction(nameof(Index));
            }

            return View(new AdminUserFormViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                Role = role,
                IsActive = user.IsActive
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminUserFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Id))
                return NotFound();

            var user = await _userManager.FindByIdAsync(model.Id);

            if (user == null)
                return NotFound();

            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault(r => r == "Student" || r == "Professor");

            if (role == null)
            {
                TempData["Error"] = "Only Student and Professor accounts can be edited here.";
                return RedirectToAction(nameof(Index));
            }

            // Role is fixed when editing.
            model.Role = role;
            ModelState.Remove(nameof(model.Role));

            if (!ModelState.IsValid)
                return View(model);

            var newEmail = model.Email.Trim();

            user.FullName = model.FullName.Trim();
            user.IsActive = model.IsActive;

            if (!string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase))
            {
                var emailResult = await _userManager.SetEmailAsync(user, newEmail);
                var nameResult = await _userManager.SetUserNameAsync(user, newEmail);

                if (!emailResult.Succeeded || !nameResult.Succeeded)
                {
                    foreach (var error in emailResult.Errors.Concat(nameResult.Errors))
                        ModelState.AddModelError(string.Empty, error.Description);

                    return View(model);
                }
            }

            var update = await _userManager.UpdateAsync(user);

            if (!update.Succeeded)
            {
                foreach (var error in update.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            // Optional password reset.
            if (!string.IsNullOrWhiteSpace(model.Password))
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                var reset = await _userManager.ResetPasswordAsync(user, token, model.Password);

                if (!reset.Succeeded)
                {
                    foreach (var error in reset.Errors)
                        ModelState.AddModelError(nameof(model.Password), error.Description);

                    return View(model);
                }
            }

            TempData["Success"] = $"{user.FullName}'s account was updated.";

            return RedirectToAction(nameof(Index), new { role });
        }

        // ================= ACTIVATE / DEACTIVATE =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id, string? returnRole)
        {
            var user = string.IsNullOrWhiteSpace(id) ? null : await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                TempData["Error"] = "User account was not found.";
                return RedirectToAction(nameof(Index), new { role = returnRole });
            }

            var roles = await _userManager.GetRolesAsync(user);

            if (!roles.Contains("Student") && !roles.Contains("Professor"))
            {
                TempData["Error"] = "Only Student and Professor accounts can be managed here.";
                return RedirectToAction(nameof(Index), new { role = returnRole });
            }

            user.IsActive = !user.IsActive;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                TempData["Success"] = user.IsActive
                    ? $"{user.FullName}'s account has been activated."
                    : $"{user.FullName}'s account has been deactivated.";
            }
            else
            {
                TempData["Error"] = "The account status could not be updated.";
            }

            return RedirectToAction(nameof(Index), new { role = returnRole });
        }

        // ================= DELETE =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id, string? returnRole)
        {
            var user = string.IsNullOrWhiteSpace(id) ? null : await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                TempData["Error"] = "User account was not found.";
                return RedirectToAction(nameof(Index), new { role = returnRole });
            }

            var roles = await _userManager.GetRolesAsync(user);

            if (!roles.Contains("Student") && !roles.Contains("Professor"))
            {
                TempData["Error"] = "Administrator accounts cannot be deleted from this page.";
                return RedirectToAction(nameof(Index), new { role = returnRole });
            }

            if (roles.Contains("Professor") &&
                await _context.Courses.AnyAsync(c => c.ProfessorId == user.Id))
            {
                TempData["Error"] =
                    $"{user.FullName} still owns courses. Reassign or delete those courses first.";

                return RedirectToAction(nameof(Index), new { role = returnRole });
            }

            var result = await _userManager.DeleteAsync(user);

            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"{user.FullName}'s account was deleted."
                : "The account could not be deleted.";

            return RedirectToAction(nameof(Index), new { role = returnRole });
        }
    }
}
