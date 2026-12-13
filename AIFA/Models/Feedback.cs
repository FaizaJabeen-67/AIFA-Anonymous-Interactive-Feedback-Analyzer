
using System;

namespace AIFA.Models
{
    public class Feedback
    {
        public int Id { get; set; }

        public int LectureId { get; set; }

        public string LectureTitle { get; set; } = string.Empty;

        public string CourseName { get; set; } = string.Empty;

        public int UnderstandingRating { get; set; }

        public int PaceRating { get; set; }

        public int ExamplesRating { get; set; }

        public int MaterialRating { get; set; }

        public int InteractionRating { get; set; }

        public string Comment { get; set; } = string.Empty;

        public bool RequiresReExplanation { get; set; }

        public DateTime SubmittedAt { get; set; } = DateTime.Now;

        // True for sample feedback created by the demonstration-data seeder.
        public bool IsDemo { get; set; }
    }
}
