
namespace AIFA.Models
{
    public class CourseEnrollment
    {
        public int Id { get; set; }

        public string StudentId { get; set; } = string.Empty;

        public ApplicationUser? Student { get; set; }

        public int CourseId { get; set; }

        public Course? Course { get; set; }

        public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    }
}

