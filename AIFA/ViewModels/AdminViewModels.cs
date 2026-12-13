using AIFA.Models;
using System.ComponentModel.DataAnnotations;

namespace AIFA.ViewModels
{
    public class AdminDashboardViewModel
    {
        public StatisticsSummary Summary { get; set; } = new();
        public DemoDataStatus Demo { get; set; } = new();
        public List<Feedback> RecentFeedback { get; set; } = new();
        public List<Lecture> RecentLectures { get; set; } = new();
        public int AdminCount { get; set; }
    }

    public class AdminUsersPageViewModel
    {
        /// <summary>All, Student, Professor or Admin.</summary>
        public string RoleFilter { get; set; } = "All";
        public List<AdminUserViewModel> Users { get; set; } = new();
        public int StudentCount { get; set; }
        public int ProfessorCount { get; set; }
        public int AdminCount { get; set; }
        public string? CurrentUserId { get; set; }
    }

    public class AdminUserFormViewModel
    {
        public string? Id { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = "Student";

        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string? Password { get; set; }

        [Display(Name = "Account is active")]
        public bool IsActive { get; set; } = true;
    }

    public class AdminCourseFormViewModel
    {
        public int Id { get; set; }

        [Required, StringLength(150)]
        [Display(Name = "Course name")]
        public string CourseName { get; set; } = string.Empty;

        [Required, StringLength(30)]
        [Display(Name = "Course code")]
        public string CourseCode { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? Description { get; set; }

        [Required, StringLength(50)]
        public string Semester { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Professor")]
        public string? ProfessorId { get; set; }

        public string? EnrollmentCode { get; set; }

        public List<AdminUserViewModel> Professors { get; set; } = new();
    }

    public class AdminCourseListItem
    {
        public int Id { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string CourseCode { get; set; } = string.Empty;
        public string Semester { get; set; } = string.Empty;
        public string ProfessorName { get; set; } = string.Empty;
        public string? EnrollmentCode { get; set; }
        public string? ImagePath { get; set; }
        public int Lectures { get; set; }
        public int Students { get; set; }
        public int FeedbackCount { get; set; }
        public double AverageRating { get; set; }
        public bool IsDemo { get; set; }
    }

    public class FeedbackRowViewModel
    {
        public int Id { get; set; }
        public string LectureTitle { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public double AverageRating { get; set; }
        public string Sentiment { get; set; } = "Neutral";
        public bool RequiresReExplanation { get; set; }
        public string Comment { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; }
        public bool IsDemo { get; set; }
    }

    public class AdminFeedbackPageViewModel
    {
        public List<FeedbackRowViewModel> Items { get; set; } = new();
        public List<string> CourseNames { get; set; } = new();
        public string? Course { get; set; }
        public string Sentiment { get; set; } = "All";
        public int TotalMatching { get; set; }
        public int TotalFeedback { get; set; }
        public int PageSize { get; set; }
    }

    public class ProfilePageViewModel
    {
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;
    }

    public class ChangePasswordViewModel
    {
        [Required, DataType(DataType.Password)]
        [Display(Name = "Current password")]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), MinLength(8)]
        [Display(Name = "New password")]
        public string NewPassword { get; set; } = string.Empty;

        [Required, DataType(DataType.Password)]
        [Compare(nameof(NewPassword), ErrorMessage = "The new passwords do not match.")]
        [Display(Name = "Confirm new password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
