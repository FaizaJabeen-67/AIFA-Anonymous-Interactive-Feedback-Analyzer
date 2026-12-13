using AIFA.Data;
using AIFA.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace AIFA.Services
{
    /// <summary>
    /// Single place where every feedback statistic is calculated, so the
    /// admin dashboard, professor dashboard and the JSON API always agree.
    /// Nothing here is hard-coded: all figures come from the database.
    /// </summary>
    public class StatisticsService : IStatisticsService
    {
        // Same thresholds already used by the Course Heatmap view.
        public const double PositiveThreshold = 4.0;
        public const double NegativeThreshold = 3.0;

        private readonly ApplicationDbContext _context;

        public StatisticsService(ApplicationDbContext context)
        {
            _context = context;
        }

        private sealed class FeedbackRow
        {
            public int FeedbackId { get; set; }
            public int LectureId { get; set; }
            public string LectureTitle { get; set; } = string.Empty;
            public int CourseId { get; set; }
            public string? ProfessorId { get; set; }
            public int Understanding { get; set; }
            public int Pace { get; set; }
            public int Examples { get; set; }
            public int Material { get; set; }
            public int Interaction { get; set; }
            public string Comment { get; set; } = string.Empty;
            public bool ReExplain { get; set; }
            public DateTime SubmittedAt { get; set; }
            public bool IsDemo { get; set; }
        }

        private static double Overall(FeedbackRow r) =>
            (r.Understanding + r.Pace + r.Examples +
             r.Material + r.Interaction) / 5.0;

        private static int Classify(double average) =>
            average >= PositiveThreshold ? 1
            : average < NegativeThreshold ? -1
            : 0;

        private static DateTime WeekStart(DateTime date)
        {
            var diff = ((int)date.DayOfWeek + 6) % 7; // Monday = 0
            return date.Date.AddDays(-diff);
        }

        public async Task<StatisticsSummary> GetSummaryAsync(
            string? professorId = null,
            CancellationToken cancellationToken = default)
        {
            var rowsQuery =
                from f in _context.Feedbacks.AsNoTracking()
                join l in _context.Lectures.AsNoTracking()
                    on f.LectureId equals l.Id
                join c in _context.Courses.AsNoTracking()
                    on l.CourseId equals c.Id
                select new FeedbackRow
                {
                    FeedbackId = f.Id,
                    LectureId = l.Id,
                    LectureTitle = l.LectureTitle,
                    CourseId = c.Id,
                    ProfessorId = c.ProfessorId,
                    Understanding = f.UnderstandingRating,
                    Pace = f.PaceRating,
                    Examples = f.ExamplesRating,
                    Material = f.MaterialRating,
                    Interaction = f.InteractionRating,
                    Comment = f.Comment,
                    ReExplain = f.RequiresReExplanation,
                    SubmittedAt = f.SubmittedAt,
                    IsDemo = f.IsDemo
                };

            var coursesQuery = _context.Courses.AsNoTracking().AsQueryable();
            var lecturesQuery = _context.Lectures.AsNoTracking().AsQueryable();

            if (!string.IsNullOrEmpty(professorId))
            {
                rowsQuery = rowsQuery.Where(r => r.ProfessorId == professorId);
                coursesQuery = coursesQuery.Where(c => c.ProfessorId == professorId);
                lecturesQuery = lecturesQuery.Where(l =>
                    _context.Courses.Any(c =>
                        c.Id == l.CourseId && c.ProfessorId == professorId));
            }

            var rows = await rowsQuery.ToListAsync(cancellationToken);
            var courses = await coursesQuery
                .OrderBy(c => c.CourseName)
                .ToListAsync(cancellationToken);

            var lectureCountByCourse = await lecturesQuery
                .GroupBy(l => l.CourseId)
                .Select(g => new { CourseId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.CourseId, x => x.Count, cancellationToken);

            var summary = new StatisticsSummary
            {
                TotalFeedback = rows.Count,
                TotalCourses = courses.Count,
                TotalLectures = lectureCountByCourse.Values.Sum(),
                ReExplanationRequests = rows.Count(r => r.ReExplain),
                CommentCount = rows.Count(r => !string.IsNullOrWhiteSpace(r.Comment)),
                DemoFeedbackCount = rows.Count(r => r.IsDemo),
                RealFeedbackCount = rows.Count(r => !r.IsDemo),
                LatestFeedbackAt = rows.Count == 0
                    ? null
                    : rows.Max(r => r.SubmittedAt)
            };

            // ---------- user counts (administrator scope only) ----------
            if (string.IsNullOrEmpty(professorId))
            {
                summary.TotalProfessors = await CountUsersInRoleAsync(
                    "Professor", cancellationToken);
                summary.TotalStudents = await CountUsersInRoleAsync(
                    "Student", cancellationToken);
            }

            // ---------- averages, categories, sentiment ----------
            summary.Categories = new List<CategoryAverage>
            {
                new() { Name = "Understanding", Average = rows.Count == 0 ? 0 : Math.Round(rows.Average(r => (double)r.Understanding), 2) },
                new() { Name = "Lecture Pace",  Average = rows.Count == 0 ? 0 : Math.Round(rows.Average(r => (double)r.Pace), 2) },
                new() { Name = "Examples",      Average = rows.Count == 0 ? 0 : Math.Round(rows.Average(r => (double)r.Examples), 2) },
                new() { Name = "Material",      Average = rows.Count == 0 ? 0 : Math.Round(rows.Average(r => (double)r.Material), 2) },
                new() { Name = "Interaction",   Average = rows.Count == 0 ? 0 : Math.Round(rows.Average(r => (double)r.Interaction), 2) }
            };

            summary.AverageRating = rows.Count == 0
                ? 0
                : Math.Round(rows.Average(x => Overall(x)), 2);

            summary.Positive = rows.Count(r => Classify(Overall(r)) == 1);
            summary.Negative = rows.Count(r => Classify(Overall(r)) == -1);
            summary.Neutral = rows.Count - summary.Positive - summary.Negative;

            if (rows.Count > 0)
            {
                summary.PositivePercent = Math.Round(summary.Positive * 100.0 / rows.Count, 1);
                summary.NegativePercent = Math.Round(summary.Negative * 100.0 / rows.Count, 1);
                summary.NeutralPercent = Math.Round(
                    100.0 - summary.PositivePercent - summary.NegativePercent, 1);
            }

            summary.RatingDistribution = Enumerable.Range(1, 5)
                .Select(star => new RatingBucket
                {
                    Rating = star,
                    Count = rows.Count(r =>
                        (int)Math.Round(Overall(r), MidpointRounding.AwayFromZero) == star)
                })
                .ToList();

            // ---------- weekly trend ----------
            if (rows.Count > 0)
            {
                var grouped = rows
                    .GroupBy(r => WeekStart(r.SubmittedAt))
                    .ToDictionary(g => g.Key, g => g.ToList());

                var last = grouped.Keys.Max();
                var first = grouped.Keys.Min();

                // Show at most the latest 12 weeks.
                if ((last - first).TotalDays > 7 * 11)
                    first = last.AddDays(-7 * 11);

                for (var week = first; week <= last; week = week.AddDays(7))
                {
                    grouped.TryGetValue(week, out var items);

                    summary.Trend.Add(new TrendPoint
                    {
                        Label = week.ToString("dd MMM"),
                        Count = items?.Count ?? 0,
                        AverageRating = items == null || items.Count == 0
                            ? 0
                            : Math.Round(items.Average(x => Overall(x)), 2)
                    });
                }
            }

            // ---------- professor names ----------
            var professorIds = courses
                .Where(c => c.ProfessorId != null)
                .Select(c => c.ProfessorId!)
                .Distinct()
                .ToList();

            var professorNames = await _context.Users
                .AsNoTracking()
                .Where(u => professorIds.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);

            string NameOf(string? id) =>
                id != null && professorNames.TryGetValue(id, out var n)
                    ? n
                    : "Unassigned";

            // ---------- course-wise ----------
            foreach (var course in courses)
            {
                var items = rows.Where(r => r.CourseId == course.Id).ToList();

                summary.Courses.Add(new CourseStatistic
                {
                    CourseId = course.Id,
                    CourseName = course.CourseName,
                    CourseCode = course.CourseCode,
                    ProfessorName = NameOf(course.ProfessorId),
                    LectureCount = lectureCountByCourse.TryGetValue(course.Id, out var lc) ? lc : 0,
                    FeedbackCount = items.Count,
                    AverageRating = items.Count == 0 ? 0 : Math.Round(items.Average(x => Overall(x)), 2),
                    ReExplanationRequests = items.Count(r => r.ReExplain),
                    Positive = items.Count(r => Classify(Overall(r)) == 1),
                    Negative = items.Count(r => Classify(Overall(r)) == -1),
                    Neutral = items.Count(r => Classify(Overall(r)) == 0)
                });
            }

            // ---------- professor-wise ----------
            foreach (var group in courses
                .Where(c => c.ProfessorId != null)
                .GroupBy(c => c.ProfessorId!))
            {
                var courseIds = group.Select(c => c.Id).ToHashSet();
                var items = rows.Where(r => courseIds.Contains(r.CourseId)).ToList();

                summary.Professors.Add(new ProfessorStatistic
                {
                    ProfessorId = group.Key,
                    ProfessorName = NameOf(group.Key),
                    CourseCount = courseIds.Count,
                    FeedbackCount = items.Count,
                    AverageRating = items.Count == 0 ? 0 : Math.Round(items.Average(x => Overall(x)), 2),
                    Positive = items.Count(r => Classify(Overall(r)) == 1),
                    Negative = items.Count(r => Classify(Overall(r)) == -1),
                    Neutral = items.Count(r => Classify(Overall(r)) == 0)
                });
            }

            summary.Professors = summary.Professors
                .OrderByDescending(p => p.AverageRating)
                .ToList();

            // ---------- weakest lectures (needs at least 2 responses) ----------
            var courseNameById = courses.ToDictionary(c => c.Id, c => c.CourseName);

            summary.WeakestLectures = rows
                .GroupBy(r => r.LectureId)
                .Where(g => g.Count() >= 2)
                .Select(g => new LectureStatistic
                {
                    LectureId = g.Key,
                    LectureTitle = g.First().LectureTitle,
                    CourseName = courseNameById.TryGetValue(g.First().CourseId, out var cn) ? cn : "",
                    FeedbackCount = g.Count(),
                    AverageRating = Math.Round(g.Average(x => Overall(x)), 2),
                    ReExplanationRequests = g.Count(r => r.ReExplain)
                })
                .OrderBy(l => l.AverageRating)
                .Take(5)
                .ToList();

            return summary;
        }

        private async Task<int> CountUsersInRoleAsync(
            string roleName, CancellationToken cancellationToken)
        {
            return await (
                from ur in _context.UserRoles
                join r in _context.Roles on ur.RoleId equals r.Id
                where r.Name == roleName
                select ur.UserId)
                .CountAsync(cancellationToken);
        }
    }
}
