using EmployeeTrackingSystem.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmployeeTrackingSystem.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var sp     = scope.ServiceProvider;
        var ctx    = sp.GetRequiredService<ApplicationDbContext>();
        var uMgr   = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var rMgr   = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = sp.GetRequiredService<ILogger<ApplicationDbContext>>();
        var env    = sp.GetRequiredService<IWebHostEnvironment>();

        try
        {
            logger.LogInformation("Applying migrations…");
            // Use EnsureCreated which reliably creates all tables from the EF model,
            // then fall back to MigrateAsync for subsequent schema changes.
            var created = await ctx.Database.EnsureCreatedAsync();
            if (created)
            {
                logger.LogInformation("Database created from EF model (EnsureCreated).");
                // Record the migration as applied so future MigrateAsync calls are consistent
                await ctx.Database.ExecuteSqlRawAsync(
                    "CREATE TABLE IF NOT EXISTS \"__EFMigrationsHistory\" (\"MigrationId\" TEXT NOT NULL PRIMARY KEY, \"ProductVersion\" TEXT NOT NULL)");
                await ctx.Database.ExecuteSqlRawAsync(
                    "INSERT OR IGNORE INTO \"__EFMigrationsHistory\" VALUES ('20240115000001_FullSchema', '8.0.11')");
            }
            else
            {
                // DB already exists — apply any pending migrations
                await ctx.Database.MigrateAsync();
                logger.LogInformation("Migrations applied.");
            }
            logger.LogInformation("Database ready.");

            await SeedRolesAsync(rMgr, logger);
            await SeedAdminAsync(uMgr, config, logger);

            if (env.IsDevelopment())
                await SeedDevelopmentDataAsync(ctx, uMgr, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Database initialisation failed.");
            throw;
        }
    }

    // ── Roles ────────────────────────────────────────────────────────────
    private static async Task SeedRolesAsync(RoleManager<IdentityRole> rm, ILogger logger)
    {
        string[] roles = ["Admin", "Manager", "Employee"];
        foreach (var role in roles)
        {
            if (!await rm.RoleExistsAsync(role))
            {
                await rm.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Created role {Role}", role);
            }
        }
    }

    // ── Admin account ────────────────────────────────────────────────────
    private static async Task SeedAdminAsync(
        UserManager<ApplicationUser> um, IConfiguration cfg, ILogger logger)
    {
        var email    = cfg["AdminSeed:Email"]    ?? "admin@ets.local";
        var password = cfg["AdminSeed:Password"] ?? "Admin@12345";

        if (await um.FindByEmailAsync(email) is null)
        {
            var user = new ApplicationUser
            {
                UserName       = email,
                Email          = email,
                EmailConfirmed = true
            };
            var result = await um.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await um.AddToRoleAsync(user, "Admin");
                logger.LogInformation("Admin account seeded: {Email}", email);
            }
            else
            {
                logger.LogError("Admin seed failed: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }

    // ── Development seed data ────────────────────────────────────────────
    private static async Task SeedDevelopmentDataAsync(
        ApplicationDbContext ctx,
        UserManager<ApplicationUser> um,
        ILogger logger)
    {
        // --- Departments ---
        if (!ctx.Departments.Any())
        {
            ctx.Departments.AddRange(
                new Department { DepartmentId = 1, DepartmentName = "Engineering",   Description = "Software & systems engineering" },
                new Department { DepartmentId = 2, DepartmentName = "Human Resources", Description = "People & culture" },
                new Department { DepartmentId = 3, DepartmentName = "Finance",       Description = "Accounting & financial planning" }
            );
            await ctx.SaveChangesAsync();
            logger.LogInformation("Departments seeded.");
        }

        // --- Employees + users ---
        if (!ctx.Employees.Any())
        {
            var seedUsers = new[]
            {
                new { Email = "manager1@ets.local",  Pass = "Manager@12345", Role = "Manager",  Name = "David Chen",    Dept = 1, Phone = "555-0101", MgrId = (int?)null },
                new { Email = "manager2@ets.local",  Pass = "Manager@12345", Role = "Manager",  Name = "Sarah Miller",  Dept = 2, Phone = "555-0102", MgrId = (int?)null },
                new { Email = "emp1@ets.local",      Pass = "Employee@12345",Role = "Employee", Name = "Alice Johnson",  Dept = 1, Phone = "555-0201", MgrId = (int?)1 },
                new { Email = "emp2@ets.local",      Pass = "Employee@12345",Role = "Employee", Name = "Bob Smith",      Dept = 1, Phone = "555-0202", MgrId = (int?)1 },
                new { Email = "emp3@ets.local",      Pass = "Employee@12345",Role = "Employee", Name = "Carol Williams", Dept = 2, Phone = "555-0203", MgrId = (int?)2 },
                new { Email = "emp4@ets.local",      Pass = "Employee@12345",Role = "Employee", Name = "Daniel Brown",   Dept = 3, Phone = "555-0204", MgrId = (int?)null },
                new { Email = "emp5@ets.local",      Pass = "Employee@12345",Role = "Employee", Name = "Eva Martinez",   Dept = 3, Phone = "555-0205", MgrId = (int?)null },
            };

            // First pass: create employees without manager refs
            var empIdMap = new Dictionary<string, int>();
            int empId = 1;
            foreach (var s in seedUsers)
            {
                if (await um.FindByEmailAsync(s.Email) is not null) continue;

                var appUser = new ApplicationUser
                {
                    UserName = s.Email, Email = s.Email, EmailConfirmed = true
                };
                var res = await um.CreateAsync(appUser, s.Pass);
                if (!res.Succeeded) continue;
                await um.AddToRoleAsync(appUser, s.Role);

                var emp = new Employee
                {
                    FullName      = s.Name,
                    Email         = s.Email,
                    PhoneNumber   = s.Phone,
                    DepartmentId  = s.Dept,
                    DateOfJoining = DateTime.UtcNow.AddMonths(-empId * 3),
                    IsActive      = true,
                    CreatedAt     = DateTime.UtcNow,
                    UserId        = appUser.Id
                };
                ctx.Employees.Add(emp);
                await ctx.SaveChangesAsync();

                appUser.EmployeeId = emp.EmployeeId;
                await um.UpdateAsync(appUser);
                empIdMap[s.Email] = emp.EmployeeId;
                empId++;
            }

            // Second pass: assign manager references
            foreach (var s in seedUsers.Where(x => x.MgrId.HasValue))
            {
                var mgrEmail = seedUsers[s.MgrId!.Value - 1].Email;
                if (empIdMap.TryGetValue(s.Email, out var eId) &&
                    empIdMap.TryGetValue(mgrEmail, out var mId))
                {
                    var emp = await ctx.Employees.FindAsync(eId);
                    if (emp != null) { emp.ManagerId = mId; }
                }
            }
            await ctx.SaveChangesAsync();
            logger.LogInformation("Employees seeded.");
        }

        // --- Sample attendance (last 7 days for each employee) ---
        if (!ctx.Attendances.Any())
        {
            var employees = await ctx.Employees.AsNoTracking().ToListAsync();
            var now = DateTime.UtcNow;

            foreach (var emp in employees)
            {
                for (int d = 6; d >= 0; d--)
                {
                    var date    = now.AddDays(-d).Date;
                    // Skip weekends
                    if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;

                    var checkIn  = date.AddHours(8).AddMinutes(new Random(emp.EmployeeId + d).Next(0, 30));
                    var checkOut = checkIn.AddHours(8).AddMinutes(new Random(emp.EmployeeId + d + 1).Next(0, 60));

                    ctx.Attendances.Add(new Attendance
                    {
                        EmployeeId       = emp.EmployeeId,
                        CheckInTime      = checkIn,
                        CheckOutTime     = d == 0 ? null : checkOut,  // today still active
                        AttendanceDate   = date,
                        AttendanceStatus = checkIn.Hour > 8 || checkIn.Minute > 15
                            ? AttendanceStatus.Late : AttendanceStatus.Present
                    });
                }
            }
            await ctx.SaveChangesAsync();
            logger.LogInformation("Attendance records seeded.");
        }

        // --- Sample work sessions + activity logs ---
        if (!ctx.WorkSessions.Any())
        {
            var employees = await ctx.Employees.AsNoTracking().ToListAsync();
            var now = DateTime.UtcNow;

            foreach (var emp in employees)
            {
                var sessionStart = now.Date.AddHours(8);
                var session = new WorkSession
                {
                    EmployeeId    = emp.EmployeeId,
                    StartTime     = sessionStart,
                    EndTime       = now.AddHours(-1),
                    SessionStatus = SessionStatus.Closed
                };
                ctx.WorkSessions.Add(session);
                await ctx.SaveChangesAsync();

                // 3 activity intervals: Active, Idle, Active
                var intervals = new[]
                {
                    ("Active", sessionStart,                sessionStart.AddHours(2)),
                    ("Idle",   sessionStart.AddHours(2),    sessionStart.AddHours(2).AddMinutes(10)),
                    ("Active", sessionStart.AddHours(2).AddMinutes(10), session.EndTime!.Value)
                };
                foreach (var (atype, start, end) in intervals)
                {
                    ctx.ActivityLogs.Add(new ActivityLog
                    {
                        WorkSessionId     = session.WorkSessionId,
                        ActivityType      = atype,
                        StartTime         = start,
                        EndTime           = end,
                        DurationInSeconds = (int)(end - start).TotalSeconds
                    });
                }
                await ctx.SaveChangesAsync();
            }
            logger.LogInformation("Work sessions and activity logs seeded.");
        }
    }
}
