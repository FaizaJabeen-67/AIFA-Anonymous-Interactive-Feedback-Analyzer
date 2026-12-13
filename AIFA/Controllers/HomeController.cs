
using AIFA.Data;
using AIFA.Models;
using AIFA.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Security.Cryptography;

namespace AIFA.Controllers
{
    [Authorize(Roles = "Professor")]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly IStatisticsService _statistics;

        public HomeController(
            ApplicationDbContext context,
            IWebHostEnvironment environment,
            IStatisticsService statistics)
        {
            _context = context;
            _environment = environment;
            _statistics = statistics;
        }

        // ================= PROFESSOR ID =================

        private string CurrentProfessorId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException(
                "Professor identity was not found.");

        // ================= OWNERSHIP QUERIES =================

        private IQueryable<Course> ProfessorCourses =>
            _context.Courses.Where(c =>
                c.ProfessorId == CurrentProfessorId);

        private IQueryable<Lecture> ProfessorLectures =>
            _context.Lectures.Where(l =>
                _context.Courses.Any(c =>
                    c.Id == l.CourseId &&
                    c.ProfessorId == CurrentProfessorId));

        private IQueryable<Feedback> ProfessorFeedback =>
            _context.Feedbacks.Where(f =>
                _context.Lectures.Any(l =>
                    l.Id == f.LectureId &&
                    _context.Courses.Any(c =>
                        c.Id == l.CourseId &&
                        c.ProfessorId == CurrentProfessorId)));

        // ================= IMAGE UPLOAD =================

        private async Task<string?> SaveCourseImageAsync(
            IFormFile? image)
        {
            if (image == null || image.Length == 0)
                return null;

            const long maxFileSize = 5 * 1024 * 1024;

            if (image.Length > maxFileSize)
                throw new InvalidOperationException(
                    "Course image must be smaller than 5 MB.");

            var extension =
                Path.GetExtension(image.FileName).ToLowerInvariant();

            var allowedExtensions =
                new[] { ".jpg", ".jpeg", ".png", ".webp" };

            if (!allowedExtensions.Contains(extension))
                throw new InvalidOperationException(
                    "Only JPG, JPEG, PNG and WEBP images are allowed.");

            // Check actual image signature.
            await using (var input = image.OpenReadStream())
            {
                var header = new byte[12];

                var bytesRead = await input.ReadAsync(
                    header.AsMemory(0, header.Length));

                bool validImage = extension switch
                {
                    ".jpg" or ".jpeg" =>
                        bytesRead >= 3 &&
                        header[0] == 0xFF &&
                        header[1] == 0xD8 &&
                        header[2] == 0xFF,

                    ".png" =>
                        bytesRead >= 8 &&
                        header[0] == 0x89 &&
                        header[1] == 0x50 &&
                        header[2] == 0x4E &&
                        header[3] == 0x47,

                    ".webp" =>
                        bytesRead >= 12 &&
                        header[0] == 0x52 &&
                        header[1] == 0x49 &&
                        header[2] == 0x46 &&
                        header[3] == 0x46 &&
                        header[8] == 0x57 &&
                        header[9] == 0x45 &&
                        header[10] == 0x42 &&
                        header[11] == 0x50,

                    _ => false
                };

                if (!validImage)
                    throw new InvalidOperationException(
                        "The uploaded file is not a valid supported image.");
            }

            var webRoot = _environment.WebRootPath
                ?? Path.Combine(
                    _environment.ContentRootPath, "wwwroot");

            var folder = Path.Combine(
                webRoot, "uploads", "courses");

            Directory.CreateDirectory(folder);

            var fileName =
                $"{Guid.NewGuid():N}{extension}";

            var fullPath = Path.Combine(folder, fileName);

            await using (var output = new FileStream(
                fullPath, FileMode.CreateNew))
            {
                await image.CopyToAsync(output);
            }

            return $"/uploads/courses/{fileName}";
        }

        // ================= DELETE COURSE IMAGE =================

        private void DeleteCourseImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath))
                return;

            var fileName = Path.GetFileName(imagePath);

            if (string.IsNullOrWhiteSpace(fileName))
                return;

            var webRoot = _environment.WebRootPath
                ?? Path.Combine(
                    _environment.ContentRootPath, "wwwroot");

            var fullPath = Path.Combine(
                webRoot, "uploads", "courses", fileName);

            if (System.IO.File.Exists(fullPath))
                System.IO.File.Delete(fullPath);
        }

        // ================= ENROLLMENT CODE =================

        private async Task<string> GenerateEnrollmentCodeAsync()
        {
            const string characters =
                "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

            while (true)
            {
                var code = new string(
                    Enumerable.Range(0, 8)
                        .Select(_ =>
                            characters[RandomNumberGenerator.GetInt32(
                                characters.Length)])
                        .ToArray());

                var exists = await _context.Courses
                    .AnyAsync(c => c.EnrollmentCode == code);

                if (!exists)
                    return code;
            }
        }

        // ================= DASHBOARD =================

        public async Task<IActionResult> Index()
        {
            // Category averages, sentiment split and trend for the whole
            // course portfolio of this professor (calculated from the database).
            ViewBag.Summary = await _statistics.GetSummaryAsync(CurrentProfessorId);

            var courses = ProfessorCourses.ToList();

            var courseIds = courses.Select(c => c.Id).ToList();

            var lectures = _context.Lectures
                .Where(l => courseIds.Contains(l.CourseId))
                .ToList();

            var lectureIds = lectures.Select(l => l.Id).ToList();

            var feedback = _context.Feedbacks
                .Where(f => lectureIds.Contains(f.LectureId))
                .OrderByDescending(f => f.SubmittedAt)
                .ToList();

            ViewBag.TotalCourses = courses.Count;
            ViewBag.TotalLectures = lectures.Count;
            ViewBag.TotalFeedback = feedback.Count;

            var averageRating = feedback.Any()
                ? feedback.Average(f =>
                    (f.UnderstandingRating +
                     f.PaceRating +
                     f.ExamplesRating +
                     f.MaterialRating +
                     f.InteractionRating) / 5.0)
                : 0;

            ViewBag.AverageRating = averageRating;

            ViewBag.WarningCount = feedback.Count(f =>
                f.UnderstandingRating < 3 ||
                f.PaceRating < 3 ||
                f.ExamplesRating < 3 ||
                f.MaterialRating < 3 ||
                f.InteractionRating < 3 ||
                f.RequiresReExplanation);

            ViewBag.RecentFeedback = feedback.Take(6).ToList();

            ViewBag.Courses = courses;
            ViewBag.Lectures = lectures;

            return View();
        }

        // ================= STATISTICS =================

        [HttpGet]
        public async Task<IActionResult> Statistics()
        {
            var summary = await _statistics.GetSummaryAsync(CurrentProfessorId);

            return View(summary);
        }

        // ================= COURSES =================

        public IActionResult Courses()
        {
            var courses = ProfessorCourses
                .OrderBy(c => c.CourseName)
                .ToList();

            return View(courses);
        }

        [HttpGet]
        public IActionResult CreateCourse()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCourse(
            Course course,
            IFormFile? image)
        {
            if (!ModelState.IsValid)
                return View(course);

            try
            {
                course.ProfessorId = CurrentProfessorId;

                course.EnrollmentCode =
                    await GenerateEnrollmentCodeAsync();

                course.CreatedAt = DateTime.UtcNow;

                course.ImagePath =
                    await SaveCourseImageAsync(image);

                _context.Courses.Add(course);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Course created successfully! Share its enrollment code with students.";

                return RedirectToAction(nameof(Courses));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("image", ex.Message);
                return View(course);
            }
        }

        [HttpGet]
        public async Task<IActionResult> EditCourse(int id)
        {
            var course = await ProfessorCourses
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                return NotFound();

            return View(course);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCourse(
            Course updatedCourse,
            IFormFile? image)
        {
            var course = await ProfessorCourses
                .FirstOrDefaultAsync(c => c.Id == updatedCourse.Id);

            if (course == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                updatedCourse.ImagePath = course.ImagePath;
                return View(updatedCourse);
            }

            try
            {
                course.CourseName = updatedCourse.CourseName;
                course.CourseCode = updatedCourse.CourseCode;
                course.Description = updatedCourse.Description;
                course.Semester = updatedCourse.Semester;

                string? oldImagePath = course.ImagePath;

                if (image != null && image.Length > 0)
                {
                    var newImagePath =
                        await SaveCourseImageAsync(image);

                    course.ImagePath = newImagePath;
                }

                // Update existing lecture names.
                var lectures = await _context.Lectures
                    .Where(l => l.CourseId == course.Id)
                    .ToListAsync();

                foreach (var lecture in lectures)
                {
                    lecture.CourseName = course.CourseName;
                }

                var lectureIds = lectures.Select(l => l.Id).ToList();

                var feedbackEntries = await _context.Feedbacks
                    .Where(f => lectureIds.Contains(f.LectureId))
                    .ToListAsync();

                foreach (var feedback in feedbackEntries)
                {
                    feedback.CourseName = course.CourseName;
                }

                await _context.SaveChangesAsync();

                if (image != null && image.Length > 0)
                    DeleteCourseImage(oldImagePath);

                TempData["Success"] =
                    "Course updated successfully.";

                return RedirectToAction(nameof(Courses));
            }
            catch (InvalidOperationException ex)
            {
                updatedCourse.ImagePath = course.ImagePath;
                ModelState.AddModelError("image", ex.Message);
                return View(updatedCourse);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCourse(int id)
        {
            var course = await ProfessorCourses
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null)
                return NotFound();

            var imagePath = course.ImagePath;

            _context.Courses.Remove(course);

            await _context.SaveChangesAsync();

            DeleteCourseImage(imagePath);

            TempData["Success"] = "Course deleted successfully.";

            return RedirectToAction(nameof(Courses));
        }

        // ================= LECTURES =================

        public IActionResult Lectures()
        {
            var lectures = ProfessorLectures
                .OrderByDescending(l => l.LectureDate)
                .ToList();

            return View(lectures);
        }

        [HttpGet]
        public IActionResult CreateLecture()
        {
            ViewBag.Courses = ProfessorCourses.ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CreateLecture(Lecture lecture)
        {
            var course = ProfessorCourses
                .FirstOrDefault(c => c.Id == lecture.CourseId);

            if (course == null)
            {
                ViewBag.Courses = ProfessorCourses.ToList();
                ViewBag.Error = "Please select one of your valid courses.";

                return View(lecture);
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Courses = ProfessorCourses.ToList();
                return View(lecture);
            }

            lecture.CourseName = course.CourseName;

            _context.Lectures.Add(lecture);
            _context.SaveChanges();

            TempData["Success"] = "Lecture created successfully.";

            return RedirectToAction(nameof(Lectures));
        }

        [HttpGet]
        public IActionResult EditLecture(int id)
        {
            var lecture = ProfessorLectures
                .FirstOrDefault(l => l.Id == id);

            if (lecture == null)
                return NotFound();

            ViewBag.Courses = ProfessorCourses.ToList();

            return View(lecture);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditLecture(Lecture updatedLecture)
        {
            var lecture = ProfessorLectures
                .FirstOrDefault(l => l.Id == updatedLecture.Id);

            if (lecture == null)
                return NotFound();

            var course = ProfessorCourses
                .FirstOrDefault(c => c.Id == updatedLecture.CourseId);

            if (course == null)
            {
                ViewBag.Courses = ProfessorCourses.ToList();
                ViewBag.Error = "Please select a valid course.";

                return View(updatedLecture);
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Courses = ProfessorCourses.ToList();
                return View(updatedLecture);
            }

            lecture.CourseId = course.Id;
            lecture.CourseName = course.CourseName;
            lecture.LectureTitle = updatedLecture.LectureTitle;
            lecture.Topic = updatedLecture.Topic;
            lecture.LectureDate = updatedLecture.LectureDate;
            lecture.Description = updatedLecture.Description;

            var feedbackEntries = _context.Feedbacks
                .Where(f => f.LectureId == lecture.Id)
                .ToList();

            foreach (var feedback in feedbackEntries)
            {
                feedback.LectureTitle = lecture.LectureTitle;
                feedback.CourseName = lecture.CourseName;
            }

            _context.SaveChanges();

            TempData["Success"] = "Lecture updated successfully.";

            return RedirectToAction(nameof(Lectures));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DeleteLecture(int id)
        {
            var lecture = ProfessorLectures
                .FirstOrDefault(l => l.Id == id);

            if (lecture == null)
                return NotFound();

            _context.Lectures.Remove(lecture);
            _context.SaveChanges();

            TempData["Success"] = "Lecture deleted successfully.";

            return RedirectToAction(nameof(Lectures));
        }

        // ================= PROFESSOR FEEDBACK =================

        [HttpGet]
        public IActionResult SubmitFeedback()
        {
            ViewBag.Lectures = ProfessorLectures.ToList();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SubmitFeedback(Feedback feedback)
        {
            var lecture = ProfessorLectures
                .FirstOrDefault(l => l.Id == feedback.LectureId);

            if (lecture == null)
            {
                ViewBag.Lectures = ProfessorLectures.ToList();
                ViewBag.Error = "Please select a valid lecture.";

                return View(feedback);
            }

            if (feedback.UnderstandingRating < 1 ||
                feedback.UnderstandingRating > 5 ||
                feedback.PaceRating < 1 ||
                feedback.PaceRating > 5 ||
                feedback.ExamplesRating < 1 ||
                feedback.ExamplesRating > 5 ||
                feedback.MaterialRating < 1 ||
                feedback.MaterialRating > 5 ||
                feedback.InteractionRating < 1 ||
                feedback.InteractionRating > 5)
            {
                ViewBag.Lectures = ProfessorLectures.ToList();
                ViewBag.Error = "Please provide ratings between 1 and 5.";

                return View(feedback);
            }

            feedback.LectureTitle = lecture.LectureTitle;
            feedback.CourseName = lecture.CourseName;
            feedback.SubmittedAt = DateTime.Now;

            _context.Feedbacks.Add(feedback);
            _context.SaveChanges();

            return RedirectToAction(nameof(FeedbackOverview));
        }

        public IActionResult FeedbackOverview()
        {
            var feedback = ProfessorFeedback
                .OrderByDescending(f => f.SubmittedAt)
                .ToList();

            return View(feedback);
        }

        // ================= AI SUMMARY =================

        public IActionResult AISummary()
        {
            var feedback = ProfessorFeedback
                .OrderByDescending(f => f.SubmittedAt)
                .ToList();

            return View(feedback);
        }

        // ================= LECTURE COMPARISON =================

        [HttpGet]
        public IActionResult LectureComparison(
            int lecture1 = 0,
            int lecture2 = 0)
        {
            ViewBag.Lectures = ProfessorLectures.ToList();

            if (lecture1 == 0 ||
                lecture2 == 0 ||
                lecture1 == lecture2)
            {
                return View();
            }

            ViewBag.FirstLecture = ProfessorLectures
                .FirstOrDefault(l => l.Id == lecture1);

            ViewBag.SecondLecture = ProfessorLectures
                .FirstOrDefault(l => l.Id == lecture2);

            if (ViewBag.FirstLecture == null ||
                ViewBag.SecondLecture == null)
            {
                ViewBag.Error = "One or both selected lectures are invalid.";
                return View();
            }

            ViewBag.FirstFeedback = ProfessorFeedback
                .Where(f => f.LectureId == lecture1)
                .ToList();

            ViewBag.SecondFeedback = ProfessorFeedback
                .Where(f => f.LectureId == lecture2)
                .ToList();

            return View();
        }

        // ================= COURSE HEATMAP =================

        public IActionResult CourseHeatmap()
        {
            ViewBag.FeedbackList = ProfessorFeedback.ToList();

            var courses = ProfessorCourses.ToList();

            return View(courses);
        }

        // ================= EARLY WARNINGS =================

        public IActionResult EarlyWarnings()
        {
            ViewBag.FeedbackList = ProfessorFeedback.ToList();

            var lectures = ProfessorLectures.ToList();

            return View(lectures);
        }

        // ================= NOTIFICATIONS =================

        public IActionResult Notifications()
        {
            var feedback = ProfessorFeedback
                .OrderByDescending(f => f.SubmittedAt)
                .ToList();

            return View(feedback);
        }
    }
}
