using AIFA.ViewModels;

namespace AIFA.Services
{
    public interface IStatisticsService
    {
        /// <summary>
        /// Calculates all statistics from the database.
        /// When <paramref name="professorId"/> is supplied only the courses
        /// owned by that professor are included.
        /// </summary>
        Task<StatisticsSummary> GetSummaryAsync(
            string? professorId = null,
            CancellationToken cancellationToken = default);
    }
}
