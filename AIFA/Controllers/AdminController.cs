using AIFA.Data;
using AIFA.Services;
using AIFA.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AIFA.Controllers
{
    /// <summary>Administrator dashboard. Other admin areas have their own controllers.</summary>
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IStatisticsService _statistics;
        private readonly IDemoDataService _demoData;

        public AdminController(
            ApplicationDbContext context,
            IStatisticsService statistics,
            IDemoDataService demoData)
        {
            _context = context;
            _statistics = statistics;
            _demoData = demoData;
        }

        public async Task<IActionResult> Index()
        {
            var model = new AdminDashboardViewModel
            {
                Summary = await _statistics.GetSummaryAsync(),
                Demo = await _demoData.GetStatusAsync(),

                RecentFeedback = await _context.Feedbacks
                    .AsNoTracking()
                    .OrderByDescending(f => f.SubmittedAt)
                    .Take(8)
                    .ToListAsync(),

                RecentLectures = await _context.Lectures
                    .AsNoTracking()
                    .OrderByDescending(l => l.LectureDate)
                    .Take(6)
                    .ToListAsync(),

                AdminCount = await (
                    from ur in _context.UserRoles
                    join r in _context.Roles on ur.RoleId equals r.Id
                    where r.Name == "Admin"
                    select ur.UserId).CountAsync()
            };

            return View(model);
        }
    }
}
