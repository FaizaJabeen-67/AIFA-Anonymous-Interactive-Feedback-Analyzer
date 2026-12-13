
using AIFA.Data;
using AIFA.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AIFA.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentController : Controller
    {
        private readonly ApplicationDbContext _context;

        public StudentController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string CurrentStudentId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? string.Empty;

        // ================= STUDENT DASHBOARD =================

        public async Task<IActionResult> Index()
        {
            var studentId = CurrentStudentId;

            var courseIds = await _context.CourseEnrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId)
                .ToListAsync();

            var courses = await _context.Courses
                .Where(c => courseIds.Contains(c.Id))
                .OrderBy(c => c.CourseName)
                .ToListAsync();

            var lectures = await _context.Lectures
                .Where(l => courseIds.Contains(l.CourseId))
                .OrderByDescending(l => l.LectureDate)
                .ToListAsync();

            ViewBag.TotalCourses = courses.Count;
            ViewBag.TotalLectures = lectures.Count;

            // Feedback is anonymous, so individual student
            // submission counts are intentionally not tracked.
            ViewBag.TotalFeedback = "Private";

            ViewBag.RecentLectures = lectures
                .Take(4)
                .ToList();

            return View(courses);
        }

        // ================= MY COURSES =================

        public async Task<IActionResult> Courses()
        {
            var studentId = CurrentStudentId;

            var courses = await _context.CourseEnrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.Course!)
                .OrderBy(c => c.CourseName)
                .ToListAsync();

            return View(courses);
        }

        // ================= ENROLL IN COURSE =================

        [HttpGet]
        public async Task<IActionResult> Enroll()
        {
            var studentId = CurrentStudentId;

            var enrolledIds = _context.CourseEnrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId);

            ViewBag.AvailableCourses = await _context.Courses
                .Where(c => !enrolledIds.Contains(c.Id))
                .OrderBy(c => c.CourseName)
                .ToListAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(
            string enrollmentCode)
        {
            if (string.IsNullOrWhiteSpace(enrollmentCode))
            {
                TempData["Error"] =
                    "Please enter a course enrollment code.";

                return RedirectToAction(nameof(Enroll));
            }

            var studentId = CurrentStudentId;

            var normalizedCode = enrollmentCode
                .Trim()
                .ToUpperInvariant();

            var course = await _context.Courses
                .FirstOrDefaultAsync(c =>
                    c.EnrollmentCode == normalizedCode);

            if (course == null)
            {
                TempData["Error"] =
                    "Invalid enrollment code. Please check and try again.";

                return RedirectToAction(nameof(Enroll));
            }

            var alreadyEnrolled =
                await _context.CourseEnrollments.AnyAsync(e =>
                    e.StudentId == studentId &&
                    e.CourseId == course.Id);

            if (alreadyEnrolled)
            {
                TempData["Error"] =
                    "You are already enrolled in this course.";

                return RedirectToAction(nameof(Enroll));
            }

            var enrollment = new CourseEnrollment
            {
                StudentId = studentId,
                CourseId = course.Id,
                EnrolledAt = DateTime.UtcNow
            };

            _context.CourseEnrollments.Add(enrollment);

            try
            {
                await _context.SaveChangesAsync();

                TempData["Success"] =
                    $"Successfully enrolled in {course.CourseName}!";

                return RedirectToAction(nameof(Courses));
            }
            catch (DbUpdateException)
            {
                _context.Entry(enrollment).State =
                    EntityState.Detached;

                TempData["Error"] =
                    "Enrollment could not be completed. You may already be enrolled.";

                return RedirectToAction(nameof(Enroll));
            }
        }

        // ================= LECTURES =================

        public async Task<IActionResult> Lectures()
        {
            var studentId = CurrentStudentId;

            var courseIds = _context.CourseEnrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId);

            var lectures = await _context.Lectures
                .Where(l => courseIds.Contains(l.CourseId))
                .OrderByDescending(l => l.LectureDate)
                .ToListAsync();

            return View(lectures);
        }

        // ================= SUBMIT FEEDBACK =================

        [HttpGet]
        public async Task<IActionResult> SubmitFeedback(
            int lectureId = 0)
        {
            var studentId = CurrentStudentId;

            var courseIds = _context.CourseEnrollments
                .Where(e => e.StudentId == studentId)
                .Select(e => e.CourseId);

            var lectures = await _context.Lectures
                .Where(l => courseIds.Contains(l.CourseId))
                .OrderBy(l => l.LectureTitle)
                .ToListAsync();

            ViewBag.Lectures = lectures;

            if (lectureId != 0 &&
                !lectures.Any(l => l.Id == lectureId))
            {
                return Forbid();
            }

            return View(new Feedback
            {
                LectureId = lectureId
            });
        }

        // ================= THANK YOU =================

        public IActionResult ThankYou()
        {
            return View();
        }
    }
}
