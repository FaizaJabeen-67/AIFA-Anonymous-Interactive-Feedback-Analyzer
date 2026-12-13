
using AIFA.Data;
using AIFA.Hubs;
using AIFA.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AIFA.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FeedbackApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IHubContext<FeedbackHub> _hubContext;

        public FeedbackApiController(
            ApplicationDbContext context,
            IHubContext<FeedbackHub> hubContext)
        {
            _context = context;
            _hubContext = hubContext;
        }

        // POST: api/FeedbackApi
        [HttpPost]
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> SubmitFeedback(
            [FromBody] FeedbackSubmissionRequest request)
        {
            var studentId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(studentId))
                return Unauthorized();

            var lecture = await _context.Lectures
                .FirstOrDefaultAsync(
                    l => l.Id == request.LectureId);

            if (lecture == null)
                return NotFound(new
                {
                    message = "Lecture not found."
                });

            // Verify student enrollment.
            var isEnrolled = await _context.CourseEnrollments
                .AnyAsync(e =>
                    e.StudentId == studentId &&
                    e.CourseId == lecture.CourseId);

            if (!isEnrolled)
                return Forbid();

            var course = await _context.Courses
                .FirstOrDefaultAsync(
                    c => c.Id == lecture.CourseId);

            if (course == null)
                return NotFound(new
                {
                    message = "Course not found."
                });

            // Save anonymous feedback.
            var feedback = new Feedback
            {
                LectureId = lecture.Id,
                LectureTitle = lecture.LectureTitle,
                CourseName = lecture.CourseName,

                UnderstandingRating = request.UnderstandingRating,
                PaceRating = request.PaceRating,
                ExamplesRating = request.ExamplesRating,
                MaterialRating = request.MaterialRating,
                InteractionRating = request.InteractionRating,

                Comment = request.Comment ?? string.Empty,
                RequiresReExplanation =
                    request.RequiresReExplanation,

                SubmittedAt = DateTime.Now
            };

            _context.Feedbacks.Add(feedback);

            await _context.SaveChangesAsync();

            // Notify the relevant professor.
            if (!string.IsNullOrWhiteSpace(course.ProfessorId))
            {
                await _hubContext.Clients
                    .Group($"professor-{course.ProfessorId}")
                    .SendAsync(
                        "ReceiveFeedbackNotification",
                        new
                        {
                            FeedbackId = feedback.Id,
                            Message = "New anonymous feedback received.",
                            LectureTitle = lecture.LectureTitle,
                            CourseName = course.CourseName,
                            SubmittedAt = feedback.SubmittedAt
                        });
            }

            // Notify administrators too.
            await _hubContext.Clients
                .Group("aifa-admins")
                .SendAsync(
                    "ReceiveFeedbackNotification",
                    new
                    {
                        FeedbackId = feedback.Id,
                        Message = "New anonymous feedback received.",
                        LectureTitle = lecture.LectureTitle,
                        CourseName = course.CourseName,
                        SubmittedAt = feedback.SubmittedAt
                    });

            return Ok(new
            {
                message = "Feedback submitted successfully.",
                feedbackId = feedback.Id
            });
        }

        // GET: api/FeedbackApi
        [HttpGet]
        [Authorize(Roles = "Professor,Admin")]
        public async Task<IActionResult> GetFeedback(
            [FromQuery] int? lectureId)
        {
            var query =
                from feedback in _context.Feedbacks.AsNoTracking()
                join lecture in _context.Lectures.AsNoTracking()
                    on feedback.LectureId equals lecture.Id
                join course in _context.Courses.AsNoTracking()
                    on lecture.CourseId equals course.Id
                select new
                {
                    Feedback = feedback,
                    Course = course
                };

            if (User.IsInRole("Professor"))
            {
                var professorId = User.FindFirstValue(
                    ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(professorId))
                    return Unauthorized();

                query = query.Where(
                    x => x.Course.ProfessorId == professorId);
            }

            if (lectureId.HasValue)
            {
                query = query.Where(
                    x => x.Feedback.LectureId == lectureId.Value);
            }

            var results = await query
                .OrderByDescending(
                    x => x.Feedback.SubmittedAt)
                .Select(x => new
                {
                    x.Feedback.Id,
                    x.Feedback.LectureId,
                    x.Feedback.LectureTitle,
                    x.Feedback.CourseName,
                    x.Feedback.UnderstandingRating,
                    x.Feedback.PaceRating,
                    x.Feedback.ExamplesRating,
                    x.Feedback.MaterialRating,
                    x.Feedback.InteractionRating,
                    x.Feedback.Comment,
                    x.Feedback.RequiresReExplanation,
                    x.Feedback.SubmittedAt
                })
                .ToListAsync();

            return Ok(results);
        }
    }

    public class FeedbackSubmissionRequest
    {
        [Range(1, int.MaxValue)]
        public int LectureId { get; set; }

        [Range(1, 5)]
        public int UnderstandingRating { get; set; }

        [Range(1, 5)]
        public int PaceRating { get; set; }

        [Range(1, 5)]
        public int ExamplesRating { get; set; }

        [Range(1, 5)]
        public int MaterialRating { get; set; }

        [Range(1, 5)]
        public int InteractionRating { get; set; }

        [StringLength(2000)]
        public string? Comment { get; set; }

        public bool RequiresReExplanation { get; set; }
    }
}
