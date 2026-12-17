using EmployeeTrackingSystem.Data;
using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EmployeeTrackingSystem.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _ctx;

    public DashboardService(ApplicationDbContext ctx) => _ctx = ctx;

    // â”€â”€ New: admin real-time activity overview â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€â”€
    public async Task<AdminActivityVm> GetAdminActivityAsync(int? deptId = null)
    {
        var today = DateTime.UtcNow.Date;

        var empQ = _ctx.Employees
            .Include(e => e.Department)
            .Where(e => e.IsActive);
        if (deptId.HasValue) empQ = empQ.Where(e => e.DepartmentId == deptId.Value);

        var employees = await empQ.OrderBy(e => e.FullName).AsNoTracking().ToListAsync();

        var rows = new List<EmployeeActivityRowVm>();

        foreach (var emp in employees)
        {
            var todayAtt = await _ctx.Attendances
                .AsNoTracking()
                .FirstOrDefaultAsync(a => a.EmployeeId == emp.EmployeeId && a.AttendanceDate == today);

            var session = await _ctx.WorkSessions
                .Include(s => s.ActivityLogs)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.EmployeeId == emp.EmployeeId
                                       && s.SessionStatus == SessionStatus.Open);

            // If no open session, pick today's latest closed session
            if (session is null)
            {
                session = await _ctx.WorkSessions
                    .Include(s => s.ActivityLogs)
                    .AsNoTracking()
                    .Where(s => s.EmployeeId == emp.EmployeeId && s.StartTime.Date == today)
                    .OrderByDescending(s => s.StartTime)
                    .FirstOrDefaultAsync();
            }

            string activityState = "Offline";
            double activeMin = 0, idleMin = 0, awayMin = 0, totalMin = 0;

            if (session is not null)
            {
                var logs = session.ActivityLogs.OrderBy(l => l.StartTime).ToList();
                activeMin = logs.Where(l => l.ActivityType == "Active").Sum(l => l.DurationInSeconds) / 60.0;
                idleMin   = logs.Where(l => l.ActivityType == "Idle").Sum(l => l.DurationInSeconds) / 60.0;
                awayMin   = logs.Where(l => l.ActivityType == "Away").Sum(l => l.DurationInSeconds) / 60.0;
                totalMin  = activeMin + idleMin + awayMin;

                activityState = session.SessionStatus == SessionStatus.Open
                    ? (logs.LastOrDefault()?.ActivityType ?? "Active")
                    : "Signed Out";
            }
            else if (todayAtt is not null)
            {
                activityState = todayAtt.CheckOutTime.HasValue ? "Signed Out" : "Checked In";
            }

            rows.Add(new EmployeeActivityRowVm
            {
                EmployeeId    = emp.EmployeeId,
                FullName      = emp.FullName,
                Department    = emp.Department.DepartmentName,
                CheckedIn     = todayAtt is not null,
                CheckInTime   = todayAtt?.CheckInTime,
                ActivityState = activityState,
                ActiveMinutes = Math.Round(activeMin, 1),
                IdleMinutes   = Math.Round(idleMin, 1),
                AwayMinutes   = Math.Round(awayMin, 1),
                TotalMinutes  = Math.Round(totalMin, 1),
                SessionOpen   = session?.SessionStatus == SessionStatus.Open
            });
        }

        return new AdminActivityVm { Employees = rows };
    }

    public async Task<AdminDashboardVm> GetAdminDashboardAsync(DateTime? date = null, int? deptId = null)
    {
        var today = (date ?? DateTime.UtcNow).Date;

        var totalEmp   = await _ctx.Employees.CountAsync(e => e.IsActive);
        var presentIds = await _ctx.Attendances
            .Where(a => a.AttendanceDate == today)
            .Select(a => a.EmployeeId)
            .ToListAsync();

        var presentCount = presentIds.Count;
        var absentCount  = totalEmp - presentCount;

        // Active / Idle from open work sessions today
        var openSessionEmpIds = await _ctx.WorkSessions
            .Where(s => s.SessionStatus == SessionStatus.Open && s.StartTime.Date == today)
            .Select(s => s.EmployeeId)
            .ToListAsync();

        // For each open session, determine last activity type
        var activeNow = 0; var idleNow = 0;
        foreach (var empId in openSessionEmpIds)
        {
            var lastType = await _ctx.WorkSessions
                .Where(s => s.EmployeeId == empId && s.SessionStatus == SessionStatus.Open)
                .SelectMany(s => s.ActivityLogs)
                .OrderByDescending(l => l.StartTime)
                .Select(l => l.ActivityType)
                .FirstOrDefaultAsync();
            if (lastType == "Idle" || lastType == "Away") idleNow++;
            else activeNow++;
        }

        // Work/Active/Idle hours over last 7 days
        var weekStart = today.AddDays(-6);
        var sessions  = await _ctx.WorkSessions
            .Include(s => s.ActivityLogs)
            .AsNoTracking()
            .Where(s => s.StartTime.Date >= weekStart)
            .ToListAsync();

        double totalWork   = 0, totalActive = 0, totalIdle = 0;
        foreach (var s in sessions)
        {
            var end = s.EndTime ?? DateTime.UtcNow;
            totalWork   += (end - s.StartTime).TotalHours;
            totalActive += s.ActivityLogs.Where(l => l.ActivityType == "Active").Sum(l => l.DurationInSeconds) / 3600.0;
            totalIdle   += s.ActivityLogs.Where(l => l.ActivityType != "Active").Sum(l => l.DurationInSeconds) / 3600.0;
        }

        // Dept distribution
        var deptDist = await _ctx.Employees
            .Where(e => e.IsActive)
            .GroupBy(e => e.Department.DepartmentName)
            .Select(g => new DeptCountVm { Dept = g.Key, Count = g.Count() })
            .ToListAsync();

        // Weekly attendance (last 7 days)
        var weeklyAtt = new List<DailyCountVm>();
        for (int i = 6; i >= 0; i--)
        {
            var d     = today.AddDays(-i);
            var count = await _ctx.Attendances.CountAsync(a => a.AttendanceDate == d);
            weeklyAtt.Add(new DailyCountVm { Day = d.ToString("ddd"), Count = count });
        }

        // Active vs Idle chart (last 7 days)
        var aiChart = new List<ActiveIdleVm>();
        for (int i = 6; i >= 0; i--)
        {
            var d           = today.AddDays(-i);
            var daySessions = sessions.Where(s => s.StartTime.Date == d).ToList();
            var ah = daySessions.Sum(s => s.ActivityLogs.Where(l => l.ActivityType == "Active").Sum(l => l.DurationInSeconds)) / 3600.0;
            var ih = daySessions.Sum(s => s.ActivityLogs.Where(l => l.ActivityType != "Active").Sum(l => l.DurationInSeconds)) / 3600.0;
            aiChart.Add(new ActiveIdleVm { Day = d.ToString("ddd"), ActiveHrs = Math.Round(ah, 2), IdleHrs = Math.Round(ih, 2) });
        }

        // Recent employee status
        var recentStatus = await _ctx.Employees
            .Where(e => e.IsActive)
            .OrderBy(e => e.FullName)
            .Take(10)
            .Select(e => new RecentStatusVm
            {
                EmployeeId = e.EmployeeId,
                Name       = e.FullName,
                Department = e.Department.DepartmentName,
                Status     = e.Attendances.Any(a => a.AttendanceDate == today) ? "Present" : "Absent",
                CheckIn    = e.Attendances
                    .Where(a => a.AttendanceDate == today)
                    .Select(a => (DateTime?)a.CheckInTime)
                    .FirstOrDefault()
            })
            .ToListAsync();

        // Add activity state
        foreach (var rs in recentStatus)
        {
            var last = await _ctx.WorkSessions
                .Where(s => s.EmployeeId == rs.EmployeeId && s.SessionStatus == SessionStatus.Open)
                .SelectMany(s => s.ActivityLogs)
                .OrderByDescending(l => l.StartTime)
                .Select(l => l.ActivityType)
                .FirstOrDefaultAsync();
            rs.ActivityState = last ?? (rs.CheckIn.HasValue ? "Checked In" : "â€”");
        }

        // Recent attendance
        var recentAtt = await _ctx.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .AsNoTracking()
            .Where(a => a.AttendanceDate == today)
            .OrderByDescending(a => a.CheckInTime)
            .Take(10)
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

        return new AdminDashboardVm
        {
            TotalEmployees    = totalEmp,
            PresentToday      = presentCount,
            AbsentToday       = absentCount,
            ActiveNow         = activeNow,
            IdleNow           = idleNow,
            TotalWorkHours    = Math.Round(totalWork, 2),
            TotalActiveHours  = Math.Round(totalActive, 2),
            TotalIdleHours    = Math.Round(totalIdle, 2),
            DeptDistribution  = deptDist,
            WeeklyAttendance  = weeklyAtt,
            ActiveIdleChart   = aiChart,
            RecentEmployeeStatus = recentStatus,
            RecentAttendance  = recentAtt
        };
    }

    public async Task<ManagerDashboardVm> GetManagerDashboardAsync(int managerId)
    {
        var today = DateTime.UtcNow.Date;
        var teamIds = await _ctx.Employees
            .Where(e => e.ManagerId == managerId && e.IsActive)
            .Select(e => e.EmployeeId)
            .ToListAsync();

        var totalTeam   = teamIds.Count;
        var presentIds  = await _ctx.Attendances
            .Where(a => teamIds.Contains(a.EmployeeId) && a.AttendanceDate == today)
            .Select(a => a.EmployeeId).ToListAsync();

        var presentCount = presentIds.Count;
        var absentCount  = totalTeam - presentCount;

        int activeNow = 0, idleNow = 0;
        foreach (var empId in teamIds)
        {
            var last = await _ctx.WorkSessions
                .Where(s => s.EmployeeId == empId && s.SessionStatus == SessionStatus.Open)
                .SelectMany(s => s.ActivityLogs)
                .OrderByDescending(l => l.StartTime)
                .Select(l => l.ActivityType)
                .FirstOrDefaultAsync();
            if (last == "Idle" || last == "Away") idleNow++;
            else if (last == "Active") activeNow++;
        }

        // Team work hours today
        var teamSessions = await _ctx.WorkSessions
            .AsNoTracking()
            .Where(s => teamIds.Contains(s.EmployeeId) && s.StartTime.Date == today)
            .ToListAsync();
        double teamHrs = teamSessions.Sum(s =>
            ((s.EndTime ?? DateTime.UtcNow) - s.StartTime).TotalHours);

        var teamAtt = await _ctx.Attendances
            .Include(a => a.Employee).ThenInclude(e => e.Department)
            .AsNoTracking()
            .Where(a => teamIds.Contains(a.EmployeeId) && a.AttendanceDate == today)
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

        var teamStatus = await _ctx.Employees
            .Where(e => e.ManagerId == managerId && e.IsActive)
            .Select(e => new RecentStatusVm
            {
                EmployeeId = e.EmployeeId,
                Name       = e.FullName,
                Department = e.Department.DepartmentName,
                Status     = e.Attendances.Any(a => a.AttendanceDate == today) ? "Present" : "Absent",
                CheckIn    = e.Attendances
                    .Where(a => a.AttendanceDate == today)
                    .Select(a => (DateTime?)a.CheckInTime)
                    .FirstOrDefault()
            })
            .ToListAsync();

        return new ManagerDashboardVm
        {
            TotalTeam      = totalTeam,
            PresentToday   = presentCount,
            AbsentToday    = absentCount,
            ActiveNow      = activeNow,
            IdleNow        = idleNow,
            TeamWorkHours  = Math.Round(teamHrs, 2),
            TeamAttendance = teamAtt,
            TeamStatus     = teamStatus
        };
    }

    public async Task<EmployeeDashboardVm> GetEmployeeDashboardAsync(int employeeId)
    {
        var today     = DateTime.UtcNow.Date;
        var weekStart = today.AddDays(-(int)today.DayOfWeek);
        var monStart  = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var emp = await _ctx.Employees
            .Include(e => e.Department)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == employeeId);

        var todayAtt = await _ctx.Attendances
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.EmployeeId == employeeId && a.AttendanceDate == today);

        double todayHrs = 0;
        if (todayAtt is not null)
        {
            var end = todayAtt.CheckOutTime ?? DateTime.UtcNow;
            todayHrs = (end - todayAtt.CheckInTime).TotalHours;
        }

        var weekAtts = await _ctx.Attendances
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.AttendanceDate >= weekStart)
            .ToListAsync();
        double weekHrs = weekAtts.Sum(a =>
            ((a.CheckOutTime ?? DateTime.UtcNow) - a.CheckInTime).TotalHours);

        var monthPresent = await _ctx.Attendances
            .CountAsync(a => a.EmployeeId == employeeId && a.AttendanceDate >= monStart);

        var openSession = await _ctx.WorkSessions
            .Include(s => s.ActivityLogs)
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.EmployeeId == employeeId
                                   && s.SessionStatus == SessionStatus.Open);

        var currentActivity = "Inactive";
        if (openSession is not null)
        {
            currentActivity = openSession.ActivityLogs
                .OrderByDescending(l => l.StartTime)
                .Select(l => l.ActivityType)
                .FirstOrDefault() ?? "Active";
        }

        var recentAtt = await _ctx.Attendances
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId)
            .OrderByDescending(a => a.AttendanceDate)
            .Take(7)
            .Select(a => new AttendanceRowVm
            {
                AttendanceId   = a.AttendanceId,
                EmployeeId     = a.EmployeeId,
                EmployeeName   = emp != null ? emp.FullName : "",
                Department     = emp != null ? emp.Department.DepartmentName : "",
                AttendanceDate = a.AttendanceDate,
                CheckInTime    = a.CheckInTime,
                CheckOutTime   = a.CheckOutTime,
                Status         = a.AttendanceStatus.ToString(),
                HoursWorked    = a.CheckOutTime.HasValue
                    ? Math.Round((a.CheckOutTime.Value - a.CheckInTime).TotalHours, 2)
                    : (double?)null
            })
            .ToListAsync();

        return new EmployeeDashboardVm
        {
            EmployeeName    = emp?.FullName ?? "",
            Department      = emp?.Department.DepartmentName ?? "",
            CheckedInToday  = todayAtt is not null,
            TodayHours      = Math.Round(todayHrs, 2),
            WeekHours       = Math.Round(weekHrs, 2),
            MonthPresent    = monthPresent,
            CurrentActivity = currentActivity,
            RecentAttendance = recentAtt
        };
    }
}

