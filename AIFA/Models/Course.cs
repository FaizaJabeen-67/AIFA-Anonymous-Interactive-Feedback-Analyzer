
using System.ComponentModel.DataAnnotations;

namespace AIFA.Models
{
    public class Course
    {
        public int Id { get; set; }

        [Required]
        [StringLength(150)]
        public string CourseName { get; set; } = string.Empty;

        [Required]
        [StringLength(30)]
        public string CourseCode { get; set; } = string.Empty;

        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [StringLength(50)]
        public string Semester { get; set; } = string.Empty;

        public string? ImagePath { get; set; }

        public string? ProfessorId { get; set; }

        public string? EnrollmentCode { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // True for courses created by the demonstration-data seeder.
        public bool IsDemo { get; set; }

        public ICollection<Lecture> Lectures { get; set; }
            = new List<Lecture>();

        public ICollection<CourseEnrollment> Enrollments { get; set; }
            = new List<CourseEnrollment>();
    }
}
