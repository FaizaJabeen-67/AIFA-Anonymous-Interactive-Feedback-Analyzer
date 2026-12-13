using AIFA.Data;
using AIFA.Models;
using AIFA.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace AIFA.Services
{
    /// <summary>
    /// Seeds, resets and restores realistic demonstration data.
    /// Everything it creates is flagged IsDemo = true so it can always be
    /// told apart from real application data.
    /// </summary>
    public class DemoDataService : IDemoDataService
    {
        public const string DemoEmailDomain = "demo.aifa.edu";

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<DemoDataService> _logger;

        public DemoDataService(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration configuration,
            ILogger<DemoDataService> logger)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _configuration = configuration;
            _logger = logger;
        }

        // ------------------------------------------------------------------
        // Demo definitions
        // ------------------------------------------------------------------

        private sealed record PersonDef(string FullName, string EmailName);

        private sealed record CourseDef(
            string Name,
            string Code,
            string EnrollmentCode,
            string Semester,
            string Description,
            string Image,
            int ProfessorIndex,
            double[] Means,   // Understanding, Pace, Examples, Material, Interaction
            double Slope,     // change of the mean per lecture
            string[] Lectures);

        private static readonly PersonDef[] Professors =
        {
            new("Dr. Ayesha Khan",   "ayesha.khan"),
            new("Dr. Bilal Ahmed",   "bilal.ahmed"),
            new("Prof. Sana Malik",  "sana.malik"),
            new("Dr. Imran Raza",    "imran.raza"),
            new("Dr. Kamran Yousaf", "kamran.yousaf"),
            new("Prof. Nadia Hussain", "nadia.hussain")
        };

        private static readonly PersonDef[] Students =
        {
            new("Hamza Tariq",     "hamza.tariq"),
            new("Zainab Fatima",   "zainab.fatima"),
            new("Ali Hassan",      "ali.hassan"),
            new("Maryam Siddiqui", "maryam.siddiqui"),
            new("Usman Sheikh",    "usman.sheikh"),
            new("Hira Noor",       "hira.noor"),
            new("Danish Iqbal",    "danish.iqbal"),
            new("Amna Javed",      "amna.javed"),
            new("Faizan Butt",     "faizan.butt"),
            new("Rabia Aslam",     "rabia.aslam"),
            new("Talha Mehmood",   "talha.mehmood"),
            new("Sidra Anwar",     "sidra.anwar"),
            new("Bilal Chaudhry",  "bilal.chaudhry"),
            new("Noor ul Ain",     "noor.ulain"),
            new("Saad Rehman",     "saad.rehman"),
            new("Iqra Shahid",     "iqra.shahid"),
            new("Omar Farooq",     "omar.farooq"),
            new("Laiba Khalid",    "laiba.khalid"),
            new("Zeeshan Ali",     "zeeshan.ali"),
            new("Mahnoor Qureshi", "mahnoor.qureshi")
        };

        private static readonly CourseDef[] Courses =
        {
            new("Programming Fundamentals", "CS-101", "DEMOPF01", "Fall 2026",
                "Introduction to programming logic, control flow, functions and problem solving in C#.",
                "/images/programming-course.jpg", 0,
                new[] { 4.3, 4.0, 4.4, 4.2, 4.1 }, 0.05,
                new[] { "Variables and Data Types", "Conditions and Loops", "Functions and Scope",
                        "Arrays and Strings", "Debugging Techniques" }),

            new("Data Structures", "CS-201", "DEMODS01", "Fall 2026",
                "Lists, stacks, queues, trees and graphs with complexity analysis.",
                "/images/data-structures-course.jpg", 1,
                new[] { 2.7, 2.2, 2.8, 3.1, 2.6 }, 0.0,
                new[] { "Linked Lists", "Stacks and Queues", "Binary Trees",
                        "Graph Traversal", "Hashing" }),

            new("Web Technologies", "CS-305", "DEMOWT01", "Fall 2026",
                "HTML, CSS, JavaScript and server-side development with ASP.NET Core.",
                "/images/web-technology-course.jpg", 2,
                new[] { 4.5, 4.3, 4.6, 4.4, 4.5 }, 0.0,
                new[] { "HTML and Semantic Markup", "Responsive CSS Layouts", "JavaScript and the DOM",
                        "ASP.NET Core MVC", "REST APIs and SignalR" }),

            new("Artificial Intelligence", "CS-410", "DEMOAI01", "Fall 2026",
                "Search, knowledge representation, machine learning basics and ethics.",
                "/images/ai-course.jpg", 3,
                new[] { 3.3, 3.0, 2.4, 3.6, 2.8 }, -0.10,
                new[] { "Intelligent Agents", "Uninformed and Informed Search", "Constraint Satisfaction",
                        "Introduction to Machine Learning", "Neural Networks" }),

            new("Database Systems", "CS-220", "DEMODB01", "Fall 2026",
                "Relational modelling, SQL, normalisation and transactions.",
                "/images/data-structures-course.jpg", 0,
                new[] { 2.6, 3.0, 3.0, 3.2, 2.8 }, 0.45,
                new[] { "ER Modelling", "SQL Queries", "Joins and Subqueries",
                        "Normalisation", "Transactions and Indexing" }),

            new("Operating Systems", "CS-310", "DEMOOS01", "Fall 2026",
                "Processes, scheduling, memory management and file systems.",
                "/images/programming-course.jpg", 1,
                new[] { 2.9, 2.5, 3.2, 3.0, 3.1 }, 0.15,
                new[] { "Processes and Threads", "CPU Scheduling", "Deadlocks",
                        "Virtual Memory", "File Systems" }),

            new("Computer Networks", "CS-330", "DEMOCN01", "Fall 2026",
                "Network layers, TCP/IP, routing and application protocols.",
                "/images/web-technology-course.jpg", 4,
                new[] { 3.8, 3.6, 3.4, 3.9, 3.5 }, 0.05,
                new[] { "OSI and TCP/IP Models", "IP Addressing", "Routing Algorithms",
                        "Transport Layer", "Network Security Basics" }),

            new("Software Engineering", "CS-340", "DEMOSE01", "Fall 2026",
                "Requirements, design patterns, testing and agile project work.",
                "/images/ai-course.jpg", 5,
                new[] { 4.1, 3.5, 4.0, 3.7, 4.3 }, 0.0,
                new[] { "Requirements Engineering", "UML and Design", "Design Patterns",
                        "Testing Strategies", "Agile and Scrum" })
        };

        private static readonly string[] PositiveComments =
        {
            "Clear explanations and the live examples made the topic easy to follow.",
            "Great lecture - the pace was comfortable and the slides were well organised.",
            "I really liked the interactive questions during class.",
            "The practical demonstration helped me understand the concept.",
            "Excellent material, I could revise everything from the notes.",
            "Very engaging session, please keep using real-world examples."
        };

        private static readonly string[] NeutralComments =
        {
            "Good lecture overall, but a few slides were rushed.",
            "Content was useful. More practice problems would help.",
            "Understandable, though I would like more time for questions.",
            "The topic was fine, the examples could be a little more varied."
        };

        private static readonly string[] NegativeComments =
        {
            "The pace was too fast and I could not keep up with the examples.",
            "Please explain this topic again, many of us were confused.",
            "Not enough examples and the material was hard to follow.",
            "There was very little interaction, it felt like a one-way lecture.",
            "The slides were too dense and the key idea was never summarised."
        };

        // ------------------------------------------------------------------
        // Status
        // ------------------------------------------------------------------

        public async Task<DemoDataStatus> GetStatusAsync(CancellationToken cancellationToken = default)
        {
            return new DemoDataStatus
            {
                TotalFeedback = await _context.Feedbacks.CountAsync(cancellationToken),
                DemoFeedback = await _context.Feedbacks.CountAsync(f => f.IsDemo, cancellationToken),
                RealFeedback = await _context.Feedbacks.CountAsync(f => !f.IsDemo, cancellationToken),
                DemoCourses = await _context.Courses.CountAsync(c => c.IsDemo, cancellationToken),
                DemoUsers = await _context.Users.CountAsync(u => u.IsDemo, cancellationToken)
            };
        }

        // ------------------------------------------------------------------
        // Seed / restore
        // ------------------------------------------------------------------

        public async Task<DemoOperationResult> SeedAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                foreach (var role in IdentitySeeder.Roles)
                {
                    if (!await _roleManager.RoleExistsAsync(role))
                        await _roleManager.CreateAsync(new IdentityRole(role));
                }

                var password = _configuration["DemoData:AccountPassword"];

                if (string.IsNullOrWhiteSpace(password))
                {
                    // No password configured: create the accounts with a random
                    // password nobody knows, so they cannot be used to sign in.
                    password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(18)) + "aA1!";

                    _logger.LogInformation(
                        "DemoData:AccountPassword is not configured. Demo accounts were " +
                        "created with a random password and cannot be used to sign in.");
                }

                var professorIds = new List<string>();
                foreach (var p in Professors)
                    professorIds.Add(await EnsureUserAsync(p, "Professor", password));

                var studentIds = new List<string>();
                foreach (var s in Students)
                    studentIds.Add(await EnsureUserAsync(s, "Student", password));

                var courseEntities = new List<Course>();

                foreach (var def in Courses)
                {
                    var course = await _context.Courses.FirstOrDefaultAsync(
                        c => c.EnrollmentCode == def.EnrollmentCode, cancellationToken);

                    if (course == null)
                    {
                        course = new Course
                        {
                            CourseName = def.Name,
                            CourseCode = def.Code,
                            Description = def.Description,
                            Semester = def.Semester,
                            ImagePath = def.Image,
                            ProfessorId = professorIds[def.ProfessorIndex],
                            EnrollmentCode = def.EnrollmentCode,
                            CreatedAt = DateTime.UtcNow,
                            IsDemo = true
                        };

                        _context.Courses.Add(course);
                    }

                    courseEntities.Add(course);
                }

                await _context.SaveChangesAsync(cancellationToken);

                // Lectures (dates spread over roughly the last eight weeks).
                var lecturesByCourse = new Dictionary<int, List<Lecture>>();

                for (var c = 0; c < Courses.Length; c++)
                {
                    var course = courseEntities[c];

                    var existing = await _context.Lectures
                        .Where(l => l.CourseId == course.Id)
                        .OrderBy(l => l.LectureDate)
                        .ToListAsync(cancellationToken);

                    if (existing.Count == 0)
                    {
                        for (var i = 0; i < Courses[c].Lectures.Length; i++)
                        {
                            var daysAgo = 54 - (i * 11) - (c * 2);

                            existing.Add(new Lecture
                            {
                                CourseId = course.Id,
                                CourseName = course.CourseName,
                                LectureTitle = Courses[c].Lectures[i],
                                Topic = Courses[c].Lectures[i],
                                Description = "Lecture " + (i + 1) + " of " + course.CourseName + ".",
                                LectureDate = DateTime.Today.AddDays(-daysAgo)
                            });
                        }

                        _context.Lectures.AddRange(existing);
                    }

                    lecturesByCourse[course.Id] = existing;
                }

                await _context.SaveChangesAsync(cancellationToken);

                // Enrollments: every course has about two thirds of the demo students.
                var enrolledStudents = new Dictionary<int, List<string>>();

                for (var c = 0; c < Courses.Length; c++)
                {
                    var course = courseEntities[c];
                    var list = new List<string>();

                    for (var s = 0; s < studentIds.Count; s++)
                    {
                        if ((s + c) % 3 == 0)
                            continue;

                        list.Add(studentIds[s]);

                        var already = await _context.CourseEnrollments.AnyAsync(
                            e => e.StudentId == studentIds[s] && e.CourseId == course.Id,
                            cancellationToken);

                        if (!already)
                        {
                            _context.CourseEnrollments.Add(new CourseEnrollment
                            {
                                StudentId = studentIds[s],
                                CourseId = course.Id,
                                EnrolledAt = DateTime.UtcNow.AddDays(-60)
                            });
                        }
                    }

                    enrolledStudents[course.Id] = list;
                }

                await _context.SaveChangesAsync(cancellationToken);

                // Feedback is generated per course, only for courses that do not
                // have demo feedback yet, so running the seeder twice never
                // duplicates statistics.
                var courseIds = courseEntities.Select(c => c.Id).ToList();

                var lectureCourse = await _context.Lectures
                    .Where(l => courseIds.Contains(l.CourseId))
                    .Select(l => new { l.Id, l.CourseId })
                    .ToListAsync(cancellationToken);

                var lectureIdsWithDemo = await _context.Feedbacks
                    .Where(f => f.IsDemo)
                    .Select(f => f.LectureId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var coursesWithDemoFeedback = lectureCourse
                    .Where(l => lectureIdsWithDemo.Contains(l.Id))
                    .Select(l => l.CourseId)
                    .ToHashSet();

                var feedbackCreated = GenerateFeedback(
                    courseEntities, lecturesByCourse, enrolledStudents, coursesWithDemoFeedback);

                if (feedbackCreated > 0)
                    await _context.SaveChangesAsync(cancellationToken);

                if (_configuration.GetValue<bool>("DemoData:LinkRealAccounts"))
                    await LinkAllRealAccountsAsync(cancellationToken);

                return new DemoOperationResult
                {
                    Success = true,
                    Message = feedbackCreated > 0
                        ? $"Demonstration data restored: {feedbackCreated} sample feedback submissions were added."
                        : "Demonstration data is already present. No new feedback was added."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Seeding demonstration data failed.");

                return new DemoOperationResult
                {
                    Success = false,
                    Message = "Demonstration data could not be created: " + ex.Message
                };
            }
        }

        // Demo courses a linked real professor takes over (good, improving, weak and mixed ones).
        private static readonly string[] LinkedCourseCodes =
            { "DEMOPF01", "DEMODB01", "DEMODS01", "DEMOOS01" };

        private async Task LinkAllRealAccountsAsync(CancellationToken cancellationToken)
        {
            var professors = (await _userManager.GetUsersInRoleAsync("Professor"))
                .Where(u => !u.IsDemo && u.IsActive)
                .OrderBy(u => u.CreatedAt)
                .ToList();

            var students = (await _userManager.GetUsersInRoleAsync("Student"))
                .Where(u => !u.IsDemo)
                .Select(u => u.Id)
                .ToList();

            // Only hand courses over once: skip when a real professor already owns a demo course.
            var realProfessorIds = professors.Select(p => p.Id).ToList();
            var alreadyLinked = await _context.Courses.AnyAsync(
                c => c.IsDemo && c.ProfessorId != null && realProfessorIds.Contains(c.ProfessorId),
                cancellationToken);

            await LinkRealAccountsAsync(
                professors.Count > 0 && !alreadyLinked ? professors[0].Id : null,
                students,
                cancellationToken);
        }

        public async Task<DemoOperationResult> LinkRealAccountsAsync(
            string? professorId,
            IEnumerable<string> studentIds,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var moved = 0;
                var enrolled = 0;

                if (!string.IsNullOrWhiteSpace(professorId))
                {
                    var courses = await _context.Courses
                        .Where(c => c.IsDemo && c.EnrollmentCode != null &&
                                    LinkedCourseCodes.Contains(c.EnrollmentCode))
                        .ToListAsync(cancellationToken);

                    foreach (var course in courses)
                    {
                        if (course.ProfessorId == professorId)
                            continue;

                        course.ProfessorId = professorId;
                        moved++;
                    }
                }

                var demoCourseIds = await _context.Courses
                    .Where(c => c.IsDemo)
                    .Select(c => c.Id)
                    .ToListAsync(cancellationToken);

                foreach (var studentId in studentIds.Distinct())
                {
                    var existing = await _context.CourseEnrollments
                        .Where(e => e.StudentId == studentId && demoCourseIds.Contains(e.CourseId))
                        .Select(e => e.CourseId)
                        .ToListAsync(cancellationToken);

                    foreach (var courseId in demoCourseIds.Except(existing))
                    {
                        _context.CourseEnrollments.Add(new CourseEnrollment
                        {
                            StudentId = studentId,
                            CourseId = courseId,
                            EnrolledAt = DateTime.UtcNow
                        });

                        enrolled++;
                    }
                }

                await _context.SaveChangesAsync(cancellationToken);

                return new DemoOperationResult
                {
                    Success = true,
                    Message = $"Accounts linked: {moved} demo course(s) assigned to the professor, " +
                              $"{enrolled} enrollment(s) added for students."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Linking accounts to demo data failed.");

                return new DemoOperationResult
                {
                    Success = false,
                    Message = "Accounts could not be linked: " + ex.Message
                };
            }
        }

        private int GenerateFeedback(
            List<Course> courses,
            Dictionary<int, List<Lecture>> lecturesByCourse,
            Dictionary<int, List<string>> enrolledStudents,
            HashSet<int> coursesWithDemoFeedback)
        {
            // Fixed seed: restoring demo data always produces the same dataset.
            var random = new Random(20260101);
            var studentBias = new Dictionary<string, double>();
            var created = 0;

            for (var c = 0; c < courses.Count; c++)
            {
                var course = courses[c];
                var def = Courses[c];
                var lectures = lecturesByCourse[course.Id].OrderBy(l => l.LectureDate).ToList();

                // Courses that already have demo feedback are left untouched.
                if (coursesWithDemoFeedback.Contains(course.Id))
                    continue;

                for (var i = 0; i < lectures.Count; i++)
                {
                    var lecture = lectures[i];

                    foreach (var studentId in enrolledStudents[course.Id])
                    {
                        if (random.NextDouble() > 0.80)
                            continue;

                        if (!studentBias.TryGetValue(studentId, out var bias))
                        {
                            bias = (random.NextDouble() - 0.5) * 0.8;
                            studentBias[studentId] = bias;
                        }

                        int Rate(int category)
                        {
                            var value = def.Means[category]
                                        + def.Slope * i
                                        + bias
                                        + (random.NextDouble() - 0.5) * 1.4;

                            return (int)Math.Max(1, Math.Min(5, Math.Round(value)));
                        }

                        var understanding = Rate(0);
                        var pace = Rate(1);
                        var examples = Rate(2);
                        var material = Rate(3);
                        var interaction = Rate(4);

                        var average = (understanding + pace + examples + material + interaction) / 5.0;

                        string comment = string.Empty;

                        if (random.NextDouble() < 0.65)
                        {
                            var pool = average >= StatisticsService.PositiveThreshold
                                ? PositiveComments
                                : average < StatisticsService.NegativeThreshold
                                    ? NegativeComments
                                    : NeutralComments;

                            comment = pool[random.Next(pool.Length)];
                        }

                        var reExplain = understanding <= 2
                            ? random.NextDouble() < 0.85
                            : understanding == 3
                                ? random.NextDouble() < 0.25
                                : random.NextDouble() < 0.04;

                        var submittedAt = lecture.LectureDate
                            .AddHours(2 + random.Next(0, 70));

                        if (submittedAt > DateTime.Now)
                            submittedAt = DateTime.Now.AddHours(-1);

                        _context.Feedbacks.Add(new Feedback
                        {
                            LectureId = lecture.Id,
                            LectureTitle = lecture.LectureTitle,
                            CourseName = course.CourseName,
                            UnderstandingRating = understanding,
                            PaceRating = pace,
                            ExamplesRating = examples,
                            MaterialRating = material,
                            InteractionRating = interaction,
                            Comment = comment,
                            RequiresReExplanation = reExplain,
                            SubmittedAt = submittedAt,
                            IsDemo = true
                        });

                        created++;
                    }
                }
            }

            return created;
        }

        private async Task<string> EnsureUserAsync(PersonDef person, string role, string password)
        {
            var email = person.EmailName + "@" + DemoEmailDomain;
            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = person.FullName,
                    EmailConfirmed = true,
                    IsActive = true,
                    IsDemo = true,
                    CreatedAt = DateTime.UtcNow.AddDays(-65)
                };

                var create = await _userManager.CreateAsync(user, password);

                if (!create.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Could not create demo account " + email + ": " +
                        string.Join("; ", create.Errors.Select(e => e.Description)));
                }
            }

            if (!await _userManager.IsInRoleAsync(user, role))
                await _userManager.AddToRoleAsync(user, role);

            return user.Id;
        }

        // ------------------------------------------------------------------
        // Reset statistics (feedback only)
        // ------------------------------------------------------------------

        public async Task<DemoOperationResult> ResetStatisticsAsync(
            bool includeRealFeedback,
            CancellationToken cancellationToken = default)
        {
            try
            {
                var query = _context.Feedbacks.AsQueryable();

                if (!includeRealFeedback)
                    query = query.Where(f => f.IsDemo);

                var deleted = await query.ExecuteDeleteAsync(cancellationToken);

                return new DemoOperationResult
                {
                    Success = true,
                    Message = $"Statistics reset: {deleted} feedback submission(s) deleted. " +
                              "Users, courses, lectures and enrollments were not changed."
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Resetting statistics failed.");

                return new DemoOperationResult
                {
                    Success = false,
                    Message = "Statistics could not be reset: " + ex.Message
                };
            }
        }

        // ------------------------------------------------------------------
        // Remove all demo data
        // ------------------------------------------------------------------

        public async Task<DemoOperationResult> RemoveDemoDataAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                await _context.Feedbacks
                    .Where(f => f.IsDemo)
                    .ExecuteDeleteAsync(cancellationToken);

                // Lectures, enrollments and any feedback on those lectures are
                // removed by the database cascade rules.
                var coursesDeleted = await _context.Courses
                    .Where(c => c.IsDemo)
                    .ExecuteDeleteAsync(cancellationToken);

                var usersDeleted = 0;
                var usersKept = 0;

                var demoUsers = await _userManager.Users
                    .Where(u => u.IsDemo)
                    .ToListAsync(cancellationToken);

                foreach (var user in demoUsers)
                {
                    // A professor who still owns a (non-demo) course is kept.
                    var ownsCourses = await _context.Courses.AnyAsync(
                        c => c.ProfessorId == user.Id, cancellationToken);

                    if (ownsCourses)
                    {
                        usersKept++;
                        continue;
                    }

                    var result = await _userManager.DeleteAsync(user);

                    if (result.Succeeded)
                        usersDeleted++;
                    else
                        usersKept++;
                }

                return new DemoOperationResult
                {
                    Success = true,
                    Message = $"Demonstration data removed: {coursesDeleted} course(s) and " +
                              $"{usersDeleted} demo account(s) deleted" +
                              (usersKept > 0 ? $", {usersKept} kept because they own other courses." : ".")
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Removing demonstration data failed.");

                return new DemoOperationResult
                {
                    Success = false,
                    Message = "Demonstration data could not be removed: " + ex.Message
                };
            }
        }
    }
}
