using AIFA.Data;
using AIFA.Hubs;
using AIFA.Models;
using AIFA.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ---------------------------------------------------------------
// Services
// ---------------------------------------------------------------

// MVC + Web API controllers
builder.Services.AddControllersWithViews();

// SignalR (real-time feedback notifications)
builder.Services.AddSignalR();

// SQL Server + Entity Framework Core
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.User.RequireUniqueEmail = true;

        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);

        options.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>()
    .AddDefaultTokenProviders();

// Authentication cookie
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";

    options.Cookie.Name = "AIFA.Auth";
    options.Cookie.HttpOnly = true;

    // SameAsRequest keeps the cookie Secure over HTTPS while still allowing
    // sign-in when the project is started with the plain-HTTP profile.
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
});

builder.Services.AddAuthorization();

// Application services
builder.Services.AddScoped<IStatisticsService, StatisticsService>();
builder.Services.AddScoped<IDemoDataService, DemoDataService>();

var app = builder.Build();

// ---------------------------------------------------------------
// Database creation, roles, administrator and demonstration data
// ---------------------------------------------------------------

using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider
        .GetRequiredService<ILoggerFactory>()
        .CreateLogger("AIFA.Startup");

    try
    {
        // Creates the database if needed and applies every migration.
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        await IdentitySeeder.SeedAsync(
            scope.ServiceProvider, app.Configuration, logger);

        // Optional: install demonstration data automatically when the database
        // has no feedback at all and demo data was never installed.
        if (app.Configuration.GetValue<bool>("DemoData:AutoSeedOnEmptyDatabase"))
        {
            var needsDemoData =
                !await db.Feedbacks.AnyAsync() &&
                !await db.Courses.AnyAsync(c => c.IsDemo);

            if (needsDemoData)
            {
                var demo = scope.ServiceProvider.GetRequiredService<IDemoDataService>();
                var result = await demo.SeedAsync();
                logger.LogInformation("Demo data: {Message}", result.Message);
            }
        }
    }
    catch (Exception ex)
    {
        logger.LogCritical(ex,
            "Database initialisation failed. Check the 'DefaultConnection' " +
            "connection string in appsettings.json and that SQL Server / LocalDB is running.");
        throw;
    }
}

// ---------------------------------------------------------------
// HTTP pipeline
// ---------------------------------------------------------------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapControllers();

// SignalR hub
app.MapHub<FeedbackHub>("/hubs/feedback");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Landing}/{action=Index}/{id?}");

app.Run();
