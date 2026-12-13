
using AIFA.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AIFA.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<Lecture> Lectures => Set<Lecture>();
        public DbSet<Feedback> Feedbacks => Set<Feedback>();
        public DbSet<CourseEnrollment> CourseEnrollments
            => Set<CourseEnrollment>();

        protected override void OnModelCreating(
            ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // A professor can own many courses.
            modelBuilder.Entity<Course>()
                .HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(c => c.ProfessorId)
                .OnDelete(DeleteBehavior.Restrict);

            // Course enrollment: one student can join a course once.
            modelBuilder.Entity<CourseEnrollment>()
                .HasOne(e => e.Student)
                .WithMany()
                .HasForeignKey(e => e.StudentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CourseEnrollment>()
                .HasOne(e => e.Course)
                .WithMany(c => c.Enrollments)
                .HasForeignKey(e => e.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CourseEnrollment>()
                .HasIndex(e => new { e.StudentId, e.CourseId })
                .IsUnique();

            // Enrollment codes must be unique when supplied.
            modelBuilder.Entity<Course>()
                .HasIndex(c => c.EnrollmentCode)
                .IsUnique()
                .HasFilter("[EnrollmentCode] IS NOT NULL");

            // One course has many lectures.
            modelBuilder.Entity<Lecture>()
                .HasOne<Course>()
                .WithMany(c => c.Lectures)
                .HasForeignKey(l => l.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            // One lecture has many anonymous feedback entries.
            modelBuilder.Entity<Feedback>()
                .HasOne<Lecture>()
                .WithMany()
                .HasForeignKey(f => f.LectureId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
