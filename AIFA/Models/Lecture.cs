using System;

namespace AIFA.Models
{
    public class Lecture
    {
        public int Id { get; set; }

        public int CourseId { get; set; }

        public string CourseName { get; set; } = string.Empty;

        public string LectureTitle { get; set; } = string.Empty;

        public string Topic { get; set; } = string.Empty;

        public DateTime LectureDate { get; set; } = DateTime.Today;

        public string Description { get; set; } = string.Empty;
    }
}

