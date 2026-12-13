using AIFA.ViewModels;

namespace AIFA.Services
{
    public interface IDemoDataService
    {
        Task<DemoDataStatus> GetStatusAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Installs (or restores) the demonstration data. Safe to run many
        /// times: existing demo accounts/courses are reused and demo feedback
        /// is only added when none exists.
        /// </summary>
        Task<DemoOperationResult> SeedAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Lets a real professor own four of the demo courses and enrols the
        /// given real students in every demo course, so the professor and
        /// student dashboards show the demo data too.
        /// </summary>
        Task<DemoOperationResult> LinkRealAccountsAsync(
            string? professorId,
            IEnumerable<string> studentIds,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Deletes feedback rows only. Users, Identity records, courses,
        /// lectures and enrollments are never touched.
        /// </summary>
        Task<DemoOperationResult> ResetStatisticsAsync(
            bool includeRealFeedback,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Removes everything the demo seeder created (feedback, courses,
        /// lectures, enrollments and demo accounts). Real accounts and real
        /// courses are untouched.
        /// </summary>
        Task<DemoOperationResult> RemoveDemoDataAsync(CancellationToken cancellationToken = default);
    }
}
