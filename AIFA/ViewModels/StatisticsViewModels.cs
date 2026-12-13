namespace AIFA.ViewModels
{
    /// <summary>Average rating of one feedback category (e.g. Understanding).</summary>
    public class CategoryAverage
    {
        public string Name { get; set; } = string.Empty;
        public double Average { get; set; }
    }

    /// <summary>How many feedback submissions fall in each overall-rating bucket (1-5).</summary>
    public class RatingBucket
    {
        public int Rating { get; set; }
        public int Count { get; set; }
    }

    /// <summary>One point of the weekly feedback trend.</summary>
    public class TrendPoint
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
        public double AverageRating { get; set; }
    }

    public class CourseStatistic
    {
        public int CourseId { get; set; }
        public string CourseName { get; set; } = string.Empty;
        public string CourseCode { get; set; } = string.Empty;
        public string ProfessorName { get; set; } = string.Empty;
        public int LectureCount { get; set; }
        public int FeedbackCount { get; set; }
        public double AverageRating { get; set; }
        public int ReExplanationRequests { get; set; }
        public int Positive { get; set; }
        public int Neutral { get; set; }
        public int Negative { get; set; }
    }

    public class ProfessorStatistic
    {
        public string ProfessorId { get; set; } = string.Empty;
        public string ProfessorName { get; set; } = string.Empty;
        public int CourseCount { get; set; }
        public int FeedbackCount { get; set; }
        public double AverageRating { get; set; }
        public int Positive { get; set; }
        public int Neutral { get; set; }
        public int Negative { get; set; }
    }

    public class LectureStatistic
    {
        public int LectureId { get; set; }
        public string LectureTitle { get; set; } = string.Empty;
        public string CourseName { get; set; } = string.Empty;
        public int FeedbackCount { get; set; }
        public double AverageRating { get; set; }
        public int ReExplanationRequests { get; set; }
    }

    /// <summary>
    /// Every statistic shown on the dashboards. All values are calculated
    /// from the Feedbacks table at the moment of the request.
    /// </summary>
    public class StatisticsSummary
    {
        public int TotalFeedback { get; set; }
        public double AverageRating { get; set; }
        public int TotalCourses { get; set; }
        public int TotalLectures { get; set; }
        public int TotalProfessors { get; set; }
        public int TotalStudents { get; set; }
        public int ReExplanationRequests { get; set; }
        public int CommentCount { get; set; }

        public int Positive { get; set; }
        public int Neutral { get; set; }
        public int Negative { get; set; }
        public double PositivePercent { get; set; }
        public double NeutralPercent { get; set; }
        public double NegativePercent { get; set; }

        public int DemoFeedbackCount { get; set; }
        public int RealFeedbackCount { get; set; }
        public DateTime? LatestFeedbackAt { get; set; }

        public List<CategoryAverage> Categories { get; set; } = new();
        public List<RatingBucket> RatingDistribution { get; set; } = new();
        public List<TrendPoint> Trend { get; set; } = new();
        public List<CourseStatistic> Courses { get; set; } = new();
        public List<ProfessorStatistic> Professors { get; set; } = new();
        public List<LectureStatistic> WeakestLectures { get; set; } = new();
    }

    public class DemoDataStatus
    {
        public int TotalFeedback { get; set; }
        public int DemoFeedback { get; set; }
        public int RealFeedback { get; set; }
        public int DemoCourses { get; set; }
        public int DemoUsers { get; set; }
        public bool DemoDataInstalled => DemoCourses > 0;
    }

    public class DemoOperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    public class AdminStatisticsPageViewModel
    {
        public StatisticsSummary Summary { get; set; } = new();
        public DemoDataStatus Demo { get; set; } = new();
        public List<AdminUserViewModel> RealProfessors { get; set; } = new();
        public List<AdminUserViewModel> RealStudents { get; set; } = new();
    }
}
