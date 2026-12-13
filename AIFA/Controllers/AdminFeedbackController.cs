using AIFA.Data;
using AIFA.Services;
using AIFA.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AIFA.Controllers
{
    /// <summary>Feedback management for administrators.</summary>
    [Authorize(Roles = "Admin")]
    public class AdminFeedbackController : Controller
    {
        private const int PageSize = 100;

        private readonly ApplicationDbContext _context;

        public AdminFeedbackController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? course, string? sentiment)
        {
            var wanted = sentiment is "Positive" or "Neutral" or "Negative"
                ? sentiment
                : "All";

            var all = await _context.Feedbacks
                .AsNoTracking()
                .OrderByDescending(f => f.SubmittedAt)
                .ToListAsync();

            var rows = all.Select(f =>
            {
                var average = (f.UnderstandingRating + f.PaceRating + f.ExamplesRating +
                               f.MaterialRating + f.InteractionRating) / 5.0;

                return new FeedbackRowViewModel
                {
                    Id = f.Id,
                    LectureTitle = f.LectureTitle,
                    CourseName = f.CourseName,
                    AverageRating = Math.Round(average, 1),
                    Sentiment = average >= StatisticsService.PositiveThreshold ? "Positive"
                              : average < StatisticsService.NegativeThreshold ? "Negative"
                              : "Neutral",
                    RequiresReExplanation = f.RequiresReExplanation,
                    Comment = f.Comment,
                    SubmittedAt = f.SubmittedAt,
                    IsDemo = f.IsDemo
                };
            }).ToList();

            var filtered = rows
                .Where(r => string.IsNullOrWhiteSpace(course) || r.CourseName == course)
                .Where(r => wanted == "All" || r.Sentiment == wanted)
                .ToList();

            return View(new AdminFeedbackPageViewModel
            {
                Items = filtered.Take(PageSize).ToList(),
                CourseNames = rows.Select(r => r.CourseName).Distinct().OrderBy(n => n).ToList(),
                Course = course,
                Sentiment = wanted,
                TotalMatching = filtered.Count,
                TotalFeedback = rows.Count,
                PageSize = PageSize
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? course, string? sentiment)
        {
            var feedback = await _context.Feedbacks.FirstOrDefaultAsync(f => f.Id == id);

            if (feedback == null)
            {
                TempData["Error"] = "That feedback entry no longer exists.";
            }
            else
            {
                _context.Feedbacks.Remove(feedback);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Feedback entry deleted.";
            }

            return RedirectToAction(nameof(Index), new { course, sentiment });
        }
    }
}
