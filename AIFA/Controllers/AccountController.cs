
using AIFA.Models;
using AIFA.ViewModels;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AIFA.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string role = "")
        {
            ViewBag.Role = role;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email,
            string password,
            string role,
            bool rememberMe = false)
        {
            ViewBag.Role = role;
            ViewBag.Email = email;

            var user = string.IsNullOrWhiteSpace(email)
                ? null
                : await _userManager.FindByEmailAsync(email.Trim());

            if (user == null || !user.IsActive)
            {
                ViewBag.Error = "Invalid email or password.";
                return View();
            }

            var roles = await _userManager.GetRolesAsync(user);

            if (string.IsNullOrWhiteSpace(role) ||
                !roles.Contains(role, StringComparer.OrdinalIgnoreCase))
            {
                ViewBag.Error = "Please select the correct account portal.";
                return View();
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                password,
                rememberMe,
                lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                ViewBag.Error = result.IsLockedOut
                    ? "Your account is temporarily locked. Try again later."
                    : "Invalid email or password.";

                return View();
            }

            if (roles.Contains("Admin"))
                return RedirectToAction("Index", "Admin");

            if (roles.Contains("Professor"))
                return RedirectToAction("Index", "Home");

            return RedirectToAction("Index", "Student");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            // Public registration cannot create administrator accounts.
            if (model.Role != "Student" && model.Role != "Professor")
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    "Please select Student or Professor.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                FullName = model.FullName.Trim(),
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var createResult = await _userManager.CreateAsync(
                user, model.Password);

            if (!createResult.Succeeded)
            {
                foreach (var error in createResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }

                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(
                user, model.Role);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }

                return View(model);
            }

            await _signInManager.SignInAsync(
                user, isPersistent: false);

            if (model.Role == "Professor")
                return RedirectToAction("Index", "Home");

            return RedirectToAction("Index", "Student");
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Landing");
        }

        // ================= PROFILE (all signed-in roles) =================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var model = await BuildProfileAsync();

            if (model == null)
                return RedirectToAction(nameof(Login));

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(ProfilePageViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction(nameof(Login));

            if (string.IsNullOrWhiteSpace(model.FullName) || model.FullName.Length > 100)
            {
                TempData["Error"] = "Please enter a full name (up to 100 characters).";
                return RedirectToAction(nameof(Profile));
            }

            user.FullName = model.FullName.Trim();

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
                await _signInManager.RefreshSignInAsync(user);

            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? "Your profile was updated."
                : "Your profile could not be updated.";

            return RedirectToAction(nameof(Profile));
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return RedirectToAction(nameof(Login));

            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ",
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .Where(m => !string.IsNullOrWhiteSpace(m)));

                return RedirectToAction(nameof(Profile));
            }

            var result = await _userManager.ChangePasswordAsync(
                user, model.CurrentPassword, model.NewPassword);

            if (!result.Succeeded)
            {
                TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
                return RedirectToAction(nameof(Profile));
            }

            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Your password was changed.";

            return RedirectToAction(nameof(Profile));
        }

        private async Task<ProfilePageViewModel?> BuildProfileAsync()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return null;

            var roles = await _userManager.GetRolesAsync(user);

            return new ProfilePageViewModel
            {
                FullName = user.FullName,
                Email = user.Email ?? string.Empty,
                CreatedAt = user.CreatedAt,
                Role = roles.FirstOrDefault() ?? string.Empty
            };
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
