
using AIFA.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AIFA.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class LecturesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public LecturesApiController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/LecturesApi
        [HttpGet]
        public async Task<IActionResult> GetLectures()
        {
            var lectures = await _context.Lectures
                .AsNoTracking()
                .OrderByDescending(l => l.LectureDate)
                .Select(l => new
                {
                    l.Id,
                    l.CourseId,
                    l.CourseName,
                    l.LectureTitle,
                    l.Topic,
                    l.LectureDate,
                    l.Description
                })
                .ToListAsync();

            return Ok(lectures);
        }

        // GET: api/LecturesApi/1
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetLecture(int id)
        {
            var lecture = await _context.Lectures
                .AsNoTracking()
                .Where(l => l.Id == id)
                .Select(l => new
                {
                    l.Id,
                    l.CourseId,
                    l.CourseName,
                    l.LectureTitle,
                    l.Topic,
                    l.LectureDate,
                    l.Description
                })
                .FirstOrDefaultAsync();

            if (lecture == null)
            {
                return NotFound(new
                {
                    message = "Lecture not found."
                });
            }

            return Ok(lecture);
        }
    }
}
