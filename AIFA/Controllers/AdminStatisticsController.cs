using AIFA.Models;
using AIFA.Services;
using AIFA.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace AIFA.Controllers
{
    /// <summary>
    /// Admin statistics page plus the demonstration-data tools
    /// (restore, reset statistics, remove demo data).
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class AdminStatisticsController : Controller
    {
        private readonly IStatisticsService _statistics;
        private readonly IDemoDataService _demoData;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminStatisticsController(
            IStatisticsService statistics,
            IDemoDataService demoData,
            UserManager<ApplicationUser> userManager)
        {
            _statistics = statistics;
            _demoData = demoData;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var professors = await _userManager.GetUsersInRoleAsync("Professor");
            var students = await _userManager.GetUsersInRoleAsync("Student");

            var model = new AdminStatisticsPageViewModel
            {
                Summary = await _statistics.GetSummaryAsync(),
                Demo = await _demoData.GetStatusAsync(),
                RealProfessors = professors.Where(u => !u.IsDemo)
                    .Select(u => new AdminUserViewModel { Id = u.Id, FullName = u.FullName, Email = u.Email ?? "" })
                    .ToList(),
                RealStudents = students.Where(u => !u.IsDemo)
                    .Select(u => new AdminUserViewModel { Id = u.Id, FullName = u.FullName, Email = u.Email ?? "" })
                    .ToList()
            };

            return View(model);
        }

        // Install or restore the demonstration data.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SeedDemoData()
        {
            var result = await _demoData.SeedAsync();
            SetMessage(result);
            return RedirectToAction(nameof(Index));
        }

        // Give real professor / student accounts access to the demo courses.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LinkAccounts(string? professorId, string? studentId)
        {
            var students = string.IsNullOrWhiteSpace(studentId)
                ? new List<string>()
                : new List<string> { studentId };

            var result = await _demoData.LinkRealAccountsAsync(professorId, students);
            SetMessage(result);
            return RedirectToAction(nameof(Index));
        }

        // Reset statistics = delete feedback only.
        // scope "demo": only sample feedback. scope "all": every feedback row.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetStatistics(string scope, string? confirmation)
        {
            var includeReal = string.Equals(scope, "all", StringComparison.OrdinalIgnoreCase);

            if (includeReal &&
                !string.Equals(confirmation?.Trim(), "RESET", StringComparison.Ordinal))
            {
                TempData["Error"] =
                    "To delete ALL feedback (including real student feedback) " +
                    "type RESET in the confirmation box. Nothing was deleted.";

                return RedirectToAction(nameof(Index));
            }

            var result = await _demoData.ResetStatisticsAsync(includeReal);
            SetMessage(result);
            return RedirectToAction(nameof(Index));
        }

        // Remove demo accounts, demo courses and all their data.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveDemoData(string? confirmation)
        {
            if (!string.Equals(confirmation?.Trim(), "REMOVE", StringComparison.Ordinal))
            {
                TempData["Error"] =
                    "Type REMOVE in the confirmation box to delete the demonstration " +
                    "accounts and courses. Nothing was deleted.";

                return RedirectToAction(nameof(Index));
            }

            var result = await _demoData.RemoveDemoDataAsync();
            SetMessage(result);
            return RedirectToAction(nameof(Index));
        }

        private void SetMessage(DemoOperationResult result)
        {
            if (result.Success)
                TempData["Success"] = result.Message;
            else
                TempData["Error"] = result.Message;
        }
    }
}
