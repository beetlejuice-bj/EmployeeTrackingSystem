using CsvHelper;
using CsvHelper.Configuration;
using EmployeeTrackingSystem.Data;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace EmployeeTrackingSystem.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _ctx;
    public ReportService(ApplicationDbContext ctx) => _ctx = ctx;

    public async Task<AttendanceReportVm> GetAttendanceReportAsync(ReportFilterVm f)
    {
        var from = f.From.Date;
        var to   = f.To.Date;

        var q = _ctx.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .AsNoTracking()
            .Where(a => a.AttendanceDate >= from && a.AttendanceDate <= to);

        if (f.DepartmentId.HasValue)
            q = q.Where(a => a.Employee.DepartmentId == f.DepartmentId.Value);
        if (f.EmployeeId.HasValue)
            q = q.Where(a => a.EmployeeId == f.EmployeeId.Value);
        if (!string.IsNullOrEmpty(f.Status) && Enum.TryParse<Models.AttendanceStatus>(f.Status, out var st))
            q = q.Where(a => a.AttendanceStatus == st);

        var rows = await q.OrderByDescending(a => a.AttendanceDate)
            .Select(a => new AttendanceRowVm
            {
                AttendanceId   = a.AttendanceId,
                EmployeeId     = a.EmployeeId,
                EmployeeName   = a.Employee.FullName,
                Department     = a.Employee.Department.DepartmentName,
                AttendanceDate = a.AttendanceDate,
                CheckInTime    = a.CheckInTime,
                CheckOutTime   = a.CheckOutTime,
                Status         = a.AttendanceStatus.ToString(),
                HoursWorked    = a.CheckOutTime.HasValue
                    ? Math.Round((a.CheckOutTime.Value - a.CheckInTime).TotalHours, 2)
                    : (double?)null
            })
            .ToListAsync();

        var total   = rows.Count;
        var present = rows.Count(r => r.Status == "Present" || r.Status == "Late");
        var absent  = rows.Count(r => r.Status == "Absent");
        var late    = rows.Count(r => r.Status == "Late");
        var hrs     = rows.Sum(r => r.HoursWorked ?? 0);

        return new AttendanceReportVm
        {
            Filter       = f,
            Rows         = rows,
            TotalDays    = total,
            TotalPresent = present,
            TotalAbsent  = absent,
            TotalLate    = late,
            TotalHours   = Math.Round(hrs, 2),
            AvgHoursPerDay = total > 0 ? Math.Round(hrs / total, 2) : 0
        };
    }

    public async Task<WorkHoursReportVm> GetWorkHoursReportAsync(ReportFilterVm f)
    {
        var from = f.From.Date;
        var to   = f.To.Date;

        var q = _ctx.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .AsNoTracking()
            .Where(a => a.AttendanceDate >= from && a.AttendanceDate <= to);

        if (f.DepartmentId.HasValue)
            q = q.Where(a => a.Employee.DepartmentId == f.DepartmentId.Value);
        if (f.EmployeeId.HasValue)
            q = q.Where(a => a.EmployeeId == f.EmployeeId.Value);

        var atts = await q.ToListAsync();
        var rows = atts.Select(a =>
        {
            double hrs = a.CheckOutTime.HasValue
                ? (a.CheckOutTime.Value - a.CheckInTime).TotalHours : 0;
            return new WorkHoursRowVm
            {
                EmployeeName = a.Employee.FullName,
                Department   = a.Employee.Department.DepartmentName,
                Date         = a.AttendanceDate,
                Hours        = Math.Round(hrs, 2),
                IsComplete   = a.CheckOutTime.HasValue
            };
        }).OrderByDescending(r => r.Date).ToList();

        var totalHrs = rows.Sum(r => r.Hours);
        return new WorkHoursReportVm
        {
            Filter         = f,
            Rows           = rows,
            TotalHours     = Math.Round(totalHrs, 2),
            AvgDailyHours  = rows.Count > 0 ? Math.Round(totalHrs / rows.Count, 2) : 0
        };
    }

    public async Task<ActivityReportVm> GetActivityReportAsync(ReportFilterVm f)
    {
        var from = f.From.Date;
        var to   = f.To.Date;

        var q = _ctx.WorkSessions
            .Include(s => s.Employee).ThenInclude(e => e.Department)
            .Include(s => s.ActivityLogs)
            .AsNoTracking()
            .Where(s => s.StartTime.Date >= from && s.StartTime.Date <= to);

        if (f.DepartmentId.HasValue)
            q = q.Where(s => s.Employee.DepartmentId == f.DepartmentId.Value);
        if (f.EmployeeId.HasValue)
            q = q.Where(s => s.EmployeeId == f.EmployeeId.Value);

        var sessions = await q.ToListAsync();

        var rows = sessions.GroupBy(s => new { s.EmployeeId, Date = s.StartTime.Date })
            .Select(g =>
            {
                var logs    = g.SelectMany(s => s.ActivityLogs).ToList();
                var active  = logs.Where(l => l.ActivityType == "Active").Sum(l => l.DurationInSeconds) / 3600.0;
                var idle    = logs.Where(l => l.ActivityType == "Idle").Sum(l => l.DurationInSeconds) / 3600.0;
                var away    = logs.Where(l => l.ActivityType == "Away").Sum(l => l.DurationInSeconds) / 3600.0;
                var first   = g.First();
                return new ActivityRowVm
                {
                    EmployeeName = first.Employee.FullName,
                    Department   = first.Employee.Department.DepartmentName,
                    Date         = g.Key.Date,
                    ActiveHours  = Math.Round(active, 2),
                    IdleHours    = Math.Round(idle, 2),
                    AwayHours    = Math.Round(away, 2),
                    TotalHours   = Math.Round(active + idle + away, 2)
                };
            })
            .OrderByDescending(r => r.Date)
            .ToList();

        return new ActivityReportVm
        {
            Filter           = f,
            Rows             = rows,
            TotalActiveHours = Math.Round(rows.Sum(r => r.ActiveHours), 2),
            TotalIdleHours   = Math.Round(rows.Sum(r => r.IdleHours), 2),
            TotalAwayHours   = Math.Round(rows.Sum(r => r.AwayHours), 2)
        };
    }

    public async Task<byte[]> ExportAttendanceCsvAsync(ReportFilterVm f)
    {
        var report = await GetAttendanceReportAsync(f);
        return ToCsv(report.Rows.Select(r => new
        {
            r.EmployeeName, r.Department,
            Date      = r.AttendanceDate.ToString("yyyy-MM-dd"),
            CheckIn   = r.CheckInTime.ToString("HH:mm"),
            CheckOut  = r.CheckOutTime?.ToString("HH:mm") ?? "",
            r.Status,
            Hours     = r.HoursWorked?.ToString("F2") ?? ""
        }));
    }

    public async Task<byte[]> ExportWorkHoursCsvAsync(ReportFilterVm f)
    {
        var report = await GetWorkHoursReportAsync(f);
        return ToCsv(report.Rows.Select(r => new
        {
            r.EmployeeName, r.Department,
            Date     = r.Date.ToString("yyyy-MM-dd"),
            Hours    = r.Hours.ToString("F2"),
            Complete = r.IsComplete ? "Yes" : "No"
        }));
    }

    private static byte[] ToCsv<T>(IEnumerable<T> records)
    {
        using var ms     = new MemoryStream();
        using var writer = new StreamWriter(ms);
        using var csv    = new CsvWriter(writer,
            new CsvConfiguration(CultureInfo.InvariantCulture));
        csv.WriteRecords(records);
        writer.Flush();
        return ms.ToArray();
    }
}

