using EmployeeTrackingSystem.Data;
using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── EF Core + SQLite ───────────────────────────────────────────────────────
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")
                     ?? "Data Source=employee_tracking.db"));

// ── ASP.NET Core Identity ──────────────────────────────────────────────────
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit           = true;
    options.Password.RequireLowercase       = true;
    options.Password.RequireUppercase       = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequiredLength         = 8;
    options.SignIn.RequireConfirmedEmail     = false;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath       = "/Account/Login";
    options.LogoutPath      = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan  = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});

// ── MVC ────────────────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();

// ── Application Services ───────────────────────────────────────────────────
builder.Services.AddScoped<IEmployeeService,    EmployeeService>();
builder.Services.AddScoped<IAttendanceService,  AttendanceService>();
builder.Services.AddScoped<IActivityService,    ActivityService>();
builder.Services.AddScoped<IDashboardService,   DashboardService>();
builder.Services.AddScoped<IReportService,      ReportService>();
builder.Services.AddScoped<IDepartmentService,  DepartmentService>();
builder.Services.AddScoped<IAuditService,       AuditService>();

// ── Logging ────────────────────────────────────────────────────────────────
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

// ── Database init + seed ───────────────────────────────────────────────────
await DbInitializer.InitializeAsync(app.Services, app.Configuration);

// ── HTTP Pipeline ──────────────────────────────────────────────────────────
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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
