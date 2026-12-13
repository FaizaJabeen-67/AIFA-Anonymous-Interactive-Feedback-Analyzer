using AIFA.Data;
using AIFA.Models;
using AIFA.Services;
using AIFA.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AIFA.Controllers
{
    /// <summary>Course management for administrators.</summary>
    [Authorize(Roles = "Admin")]
    public class AdminCoursesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IStatisticsService _statistics;

        public AdminCoursesController(
            ApplicationDbContext context,
            IStatisticsService statistics)
        {
            _context = context;
            _statistics = statistics;
        }

        private async Task<List<AdminUserViewModel>> LoadProfessorsAsync()
        {
            return await (
                from u in _context.Users.AsNoTracking()
                join ur in _context.UserRoles on u.Id equals ur.UserId
                join r in _context.Roles on ur.RoleId equals r.Id
                where r.Name == "Professor" && u.IsActive
                orderby u.FullName
                select new AdminUserViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email ?? string.Empty,
                    Role = "Professor",
                    IsActive = u.IsActive
                }).ToListAsync();
        }

        // ================= LIST =================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var summary = await _statistics.GetSummaryAsync();

            var courses = await _context.Courses
                .AsNoTracking()
                .OrderBy(c => c.CourseName)
                .ToListAsync();

            var enrollmentCounts = await _context.CourseEnrollments
                .AsNoTracking()
                .GroupBy(e => e.CourseId)
                .Select(g => new { CourseId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CourseId, x => x.Count);

            var items = courses.Select(c =>
            {
                var stat = summary.Courses.FirstOrDefault(s => s.CourseId == c.Id);

                return new AdminCourseListItem
                {
                    Id = c.Id,
                    CourseName = c.CourseName,
                    CourseCode = c.CourseCode,
                    Semester = c.Semester,
                    EnrollmentCode = c.EnrollmentCode,
                    ImagePath = c.ImagePath,
                    IsDemo = c.IsDemo,
                    ProfessorName = stat?.ProfessorName ?? "Unassigned",
                    Lectures = stat?.LectureCount ?? 0,
                    FeedbackCount = stat?.FeedbackCount ?? 0,
                    AverageRating = stat?.AverageRating ?? 0,
                    Students = enrollmentCounts.TryGetValue(c.Id, out var n) ? n : 0
                };
            }).ToList();

            return View(items);
        }

        // ================= CREATE =================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            return View(new AdminCourseFormViewModel
            {
                Professors = await LoadProfessorsAsync()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminCourseFormViewModel model)
        {
            model.Professors = await LoadProfessorsAsync();

            if (!model.Professors.Any(p => p.Id == model.ProfessorId))
                ModelState.AddModelError(nameof(model.ProfessorId), "Please choose an active professor.");

            if (!ModelState.IsValid)
                return View(model);

            var course = new Course
            {
                CourseName = model.CourseName.Trim(),
                CourseCode = model.CourseCode.Trim(),
                Description = model.Description?.Trim() ?? string.Empty,
                Semester = model.Semester.Trim(),
                ProfessorId = model.ProfessorId,
                EnrollmentCode = await EnrollmentCodeGenerator.GenerateAsync(_context),
                CreatedAt = DateTime.UtcNow
            };

            _context.Courses.Add(course);
            await _context.SaveChangesAsync();

            TempData["Success"] =
                $"Course created. Students can enrol with the code {course.EnrollmentCode}.";

            return RedirectToAction(nameof(Index));
        }

        // ================= EDIT =================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var course = await _context.Courses.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                return NotFound();

            return View(new AdminCourseFormViewModel
            {
                Id = course.Id,
                CourseName = course.CourseName,
                CourseCode = course.CourseCode,
                Description = course.Description,
                Semester = course.Semester,
                ProfessorId = course.ProfessorId,
                EnrollmentCode = course.EnrollmentCode,
                Professors = await LoadProfessorsAsync()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(AdminCourseFormViewModel model)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == model.Id);

            if (course == null)
                return NotFound();

            model.Professors = await LoadProfessorsAsync();
            model.EnrollmentCode = course.EnrollmentCode;

            // Keep the current professor selectable even if that account is inactive.
            if (model.ProfessorId != course.ProfessorId &&
                !model.Professors.Any(p => p.Id == model.ProfessorId))
            {
                ModelState.AddModelError(nameof(model.ProfessorId), "Please choose an active professor.");
            }

            if (!ModelState.IsValid)
                return View(model);

            course.CourseName = model.CourseName.Trim();
            course.CourseCode = model.CourseCode.Trim();
            course.Description = model.Description?.Trim() ?? string.Empty;
            course.Semester = model.Semester.Trim();
            course.ProfessorId = model.ProfessorId;

            // Lectures and feedback store a copy of the course name.
            var lectures = await _context.Lectures
                .Where(l => l.CourseId == course.Id)
                .ToListAsync();

            foreach (var lecture in lectures)
                lecture.CourseName = course.CourseName;

            var lectureIds = lectures.Select(l => l.Id).ToList();

            var feedback = await _context.Feedbacks
                .Where(f => lectureIds.Contains(f.LectureId))
                .ToListAsync();

            foreach (var item in feedback)
                item.CourseName = course.CourseName;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Course updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ================= DELETE =================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                return NotFound();

            // Lectures, enrollments and their feedback are removed by the
            // database cascade rules.
            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Course '{course.CourseName}' and its lectures were deleted.";

            return RedirectToAction(nameof(Index));
        }
    }
}
