using AIFA.Models;
using Microsoft.AspNetCore.Identity;

namespace AIFA.Services
{
    /// <summary>
    /// Creates the three application roles and - only when credentials are
    /// supplied through configuration - the initial administrator account.
    ///
    /// Configuration keys (user-secrets, environment variables or
    /// appsettings): AdminSeed:Email, AdminSeed:Password, AdminSeed:FullName.
    /// No default credentials are shipped with the application, and an
    /// existing administrator's password is NEVER overwritten.
    /// </summary>
    public static class IdentitySeeder
    {
        public static readonly string[] Roles = { "Student", "Professor", "Admin" };

        public static async Task SeedAsync(
            IServiceProvider services,
            IConfiguration configuration,
            ILogger logger)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            foreach (var role in Roles)
            {
                if (await roleManager.RoleExistsAsync(role))
                    continue;

                var result = await roleManager.CreateAsync(new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Could not create role '" + role + "': " +
                        string.Join("; ", result.Errors.Select(e => e.Description)));
                }
            }

            var email = configuration["AdminSeed:Email"]?.Trim();
            var password = configuration["AdminSeed:Password"];
            var fullName = configuration["AdminSeed:FullName"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                var admins = await userManager.GetUsersInRoleAsync("Admin");

                if (admins.Count == 0)
                {
                    logger.LogWarning(
                        "No administrator account exists and AdminSeed:Email / " +
                        "AdminSeed:Password are not configured. Configure them " +
                        "(see README: dotnet user-secrets) and restart to create the admin.");
                }

                return;
            }

            var admin = await userManager.FindByEmailAsync(email);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = string.IsNullOrWhiteSpace(fullName)
                        ? "AIFA Administrator"
                        : fullName.Trim(),
                    EmailConfirmed = true,
                    IsActive = true
                };

                var create = await userManager.CreateAsync(admin, password);

                if (!create.Succeeded)
                {
                    logger.LogError(
                        "Administrator account could not be created: {Errors}",
                        string.Join("; ", create.Errors.Select(e => e.Description)));
                    return;
                }

                logger.LogInformation("Administrator account created for {Email}.", email);
            }

            if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                var addRole = await userManager.AddToRoleAsync(admin, "Admin");

                if (!addRole.Succeeded)
                {
                    logger.LogError("Could not assign the Admin role to {Email}.", email);
                    return;
                }

                logger.LogInformation("Admin role assigned to {Email}.", email);
            }

            if (!admin.IsActive)
            {
                admin.IsActive = true;
                await userManager.UpdateAsync(admin);
            }
        }
    }
}
