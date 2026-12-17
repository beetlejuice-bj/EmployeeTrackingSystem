using EmployeeTrackingSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace EmployeeTrackingSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    public DbSet<Department>   Departments   { get; set; }
    public DbSet<Employee>     Employees     { get; set; }
    public DbSet<Attendance>   Attendances   { get; set; }
    public DbSet<WorkSession>  WorkSessions  { get; set; }
    public DbSet<ActivityLog>  ActivityLogs  { get; set; }
    public DbSet<LeaveRequest> LeaveRequests { get; set; }
    public DbSet<AuditLog>     AuditLogs     { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // ── Department ───────────────────────────────────────────────────
        builder.Entity<Department>(e =>
        {
            e.HasKey(d => d.DepartmentId);
            e.Property(d => d.DepartmentName).IsRequired().HasMaxLength(100);
            e.HasIndex(d => d.DepartmentName).IsUnique();
        });

        // ── Employee ─────────────────────────────────────────────────────
        builder.Entity<Employee>(e =>
        {
            e.HasKey(emp => emp.EmployeeId);
            e.HasIndex(emp => emp.Email).IsUnique();
            e.Property(emp => emp.FullName).IsRequired().HasMaxLength(150);
            e.Property(emp => emp.Email).IsRequired().HasMaxLength(200);

            // Department FK
            e.HasOne(emp => emp.Department)
             .WithMany(d => d.Employees)
             .HasForeignKey(emp => emp.DepartmentId)
             .OnDelete(DeleteBehavior.Restrict);

            // Self-referencing Manager
            e.HasOne(emp => emp.Manager)
             .WithMany(emp => emp.Subordinates)
             .HasForeignKey(emp => emp.ManagerId)
             .OnDelete(DeleteBehavior.Restrict);

            // Identity link
            e.HasOne(emp => emp.User)
             .WithOne(u => u.Employee)
             .HasForeignKey<ApplicationUser>(u => u.EmployeeId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // ── Attendance ────────────────────────────────────────────────────
        builder.Entity<Attendance>(e =>
        {
            e.HasKey(a => a.AttendanceId);

            // One record per employee per calendar day
            e.HasIndex(a => new { a.EmployeeId, a.AttendanceDate }).IsUnique();

            e.HasOne(a => a.Employee)
             .WithMany(emp => emp.Attendances)
             .HasForeignKey(a => a.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── WorkSession ───────────────────────────────────────────────────
        builder.Entity<WorkSession>(e =>
        {
            e.HasKey(ws => ws.WorkSessionId);

            e.HasOne(ws => ws.Employee)
             .WithMany(emp => emp.WorkSessions)
             .HasForeignKey(ws => ws.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── ActivityLog ───────────────────────────────────────────────────
        builder.Entity<ActivityLog>(e =>
        {
            e.HasKey(al => al.ActivityLogId);
            e.Property(al => al.ActivityType).IsRequired().HasMaxLength(50);

            e.HasOne(al => al.WorkSession)
             .WithMany(ws => ws.ActivityLogs)
             .HasForeignKey(al => al.WorkSessionId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── LeaveRequest ──────────────────────────────────────────────────
        builder.Entity<LeaveRequest>(e =>
        {
            e.HasKey(lr => lr.LeaveRequestId);

            e.HasOne(lr => lr.Employee)
             .WithMany(emp => emp.LeaveRequests)
             .HasForeignKey(lr => lr.EmployeeId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ── AuditLog ──────────────────────────────────────────────────────
        builder.Entity<AuditLog>(e =>
        {
            e.HasKey(al => al.AuditLogId);
        });
    }
}
