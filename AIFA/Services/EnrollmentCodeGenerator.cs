using AIFA.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace AIFA.Services
{
    public static class EnrollmentCodeGenerator
    {
        private const string Characters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        /// <summary>Generates an 8-character code that no course uses yet.</summary>
        public static async Task<string> GenerateAsync(ApplicationDbContext context)
        {
            while (true)
            {
                var code = new string(
                    Enumerable.Range(0, 8)
                        .Select(_ => Characters[RandomNumberGenerator.GetInt32(Characters.Length)])
                        .ToArray());

                if (!await context.Courses.AnyAsync(c => c.EnrollmentCode == code))
                    return code;
            }
        }
    }
}
