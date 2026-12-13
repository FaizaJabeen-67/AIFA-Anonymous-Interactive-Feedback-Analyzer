using AIFA.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AIFA.API.Controllers
{
    /// <summary>
    /// JSON statistics used by the dashboards to refresh charts live.
    /// Administrators receive system-wide numbers; professors receive the
    /// numbers for their own courses only.
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Professor,Admin")]
    public class StatisticsApiController : ControllerBase
    {
        private readonly IStatisticsService _statistics;

        public StatisticsApiController(IStatisticsService statistics)
        {
            _statistics = statistics;
        }

        // GET: api/StatisticsApi/summary
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary(CancellationToken cancellationToken)
        {
            string? professorId = null;

            if (!User.IsInRole("Admin"))
            {
                professorId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrEmpty(professorId))
                    return Unauthorized();
            }

            var summary = await _statistics.GetSummaryAsync(professorId, cancellationToken);

            return Ok(summary);
        }
    }
}
