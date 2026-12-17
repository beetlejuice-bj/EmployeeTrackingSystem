using EmployeeTrackingSystem.Data;
using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EmployeeTrackingSystem.Services;

public class AttendanceService : IAttendanceService
{
    private readonly ApplicationDbContext _ctx;
    private readonly ILogger<AttendanceService> _log;

    public AttendanceService(ApplicationDbContext ctx, ILogger<AttendanceService> log)
    {
        _ctx = ctx; _log = log;
    }

    public async Task<Attendance?> GetTodayAsync(int employeeId)
    {
        var today = DateTime.UtcNow.Date;
        return await _ctx.Attendances
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.AttendanceDate == today);
    }

    public async Task<CheckInResult> CheckInAsync(int employeeId)
    {
        var today = DateTime.UtcNow.Date;

        // Prevent duplicate check-in
        var existing = await _ctx.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.AttendanceDate == today);
        if (existing is not null)
            return new CheckInResult(false, "Already checked in today.");

        var now = DateTime.UtcNow;
        var status = now.TimeOfDay > new TimeSpan(8, 15, 0)
            ? AttendanceStatus.Late : AttendanceStatus.Present;

        var record = new Attendance
        {
            EmployeeId       = employeeId,
            CheckInTime      = now,
            AttendanceDate   = today,
            AttendanceStatus = status
        };

        _ctx.Attendances.Add(record);
        await _ctx.SaveChangesAsync();

        _log.LogInformation("Employee {Id} checked in at {Time}", employeeId, now);
        return new CheckInResult(true, "Checked in successfully.", record);
    }

    public async Task<CheckOutResult> CheckOutAsync(int employeeId)
    {
        var today = DateTime.UtcNow.Date;
        var record = await _ctx.Attendances
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId
                                   && a.AttendanceDate == today
                                   && a.CheckOutTime == null);
        if (record is null)
            return new CheckOutResult(false, "No active check-in found for today.");

        record.CheckOutTime = DateTime.UtcNow;
        await _ctx.SaveChangesAsync();

        _log.LogInformation("Employee {Id} checked out at {Time}", employeeId, record.CheckOutTime);
        return new CheckOutResult(true, "Checked out successfully.", record);
    }

    public async Task<IEnumerable<Attendance>> GetHistoryAsync(int employeeId, DateTime from, DateTime to)
    {
        var fromUtc = from.Date;
        var toUtc   = to.Date;
        return await _ctx.Attendances
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId
                     && a.AttendanceDate >= fromUtc
                     && a.AttendanceDate <= toUtc)
            .OrderByDescending(a => a.AttendanceDate)
            .ToListAsync();
    }

    public async Task<IEnumerable<Attendance>> GetAllTodayAsync()
    {
        var today = DateTime.UtcNow.Date;
        return await _ctx.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .AsNoTracking()
            .Where(a => a.AttendanceDate == today)
            .OrderBy(a => a.Employee.FullName)
            .ToListAsync();
    }

    public async Task<IEnumerable<Attendance>> GetTeamTodayAsync(int managerId)
    {
        var today = DateTime.UtcNow.Date;
        return await _ctx.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .AsNoTracking()
            .Where(a => a.AttendanceDate == today && a.Employee.ManagerId == managerId)
            .OrderBy(a => a.Employee.FullName)
            .ToListAsync();
    }
}
