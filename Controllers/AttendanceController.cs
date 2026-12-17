using EmployeeTrackingSystem.Services;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EmployeeTrackingSystem.Controllers;

[Authorize]
public class AttendanceController : Controller
{
    private readonly IAttendanceService _att;
    private readonly IActivityService   _act;
    private readonly IEmployeeService   _emp;

    public AttendanceController(IAttendanceService att, IActivityService act, IEmployeeService emp)
    {
        _att = att; _act = act; _emp = emp;
    }

    // GET /Attendance
    // Admins and managers who have no Employee row are sent to the All view.
    // Employees see their own personal attendance page.
    public async Task<IActionResult> Index()
    {
        // Admin has no Employee profile -- send straight to organisation-wide view
        if (User.IsInRole("Admin"))
            return RedirectToAction(nameof(All));

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var emp    = await _emp.GetByUserIdAsync(userId);

        // Manager without an Employee row -- also redirect
        if (emp is null && User.IsInRole("Manager"))
            return RedirectToAction(nameof(All));

        if (emp is null)
        {
            ViewBag.Error = "Your account is not linked to an employee record. Contact your administrator.";
            return View("NoProfile");
        }

        var today   = await _att.GetTodayAsync(emp.EmployeeId);
        var from    = DateTime.UtcNow.AddDays(-30);
        var history = await _att.GetHistoryAsync(emp.EmployeeId, from, DateTime.UtcNow);

        var weekStart = DateTime.UtcNow.Date.AddDays(-(int)DateTime.UtcNow.DayOfWeek);
        var weekRecs  = history.Where(a => a.AttendanceDate >= weekStart).ToList();

        double weekHrs = weekRecs.Sum(a =>
            a.CheckOutTime.HasValue
                ? (a.CheckOutTime.Value - a.CheckInTime).TotalHours : 0);

        var vm = new AttendanceDashboardVm
        {
            TodayRecord    = today,
            CanCheckIn     = today is null,
            CanCheckOut    = today is not null && today.CheckOutTime is null,
            CurrentStatus  = today is null
                ? "Not checked in"
                : today.CheckOutTime.HasValue ? "Checked out" : "Checked in",
            History        = history.Take(14),
            WeekPresent    = weekRecs.Count,
            WeekAbsent     = 0,
            WeekTotalHours = Math.Round(weekHrs, 2)
        };
        return View(vm);
    }

    // POST /Attendance/CheckIn
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var emp    = await _emp.GetByUserIdAsync(userId);
        if (emp is null) return RedirectToAction(nameof(All));

        var result = await _att.CheckInAsync(emp.EmployeeId);
        if (result.Success)
        {
            await _act.StartSessionAsync(emp.EmployeeId);
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }
        return RedirectToAction(nameof(Index));
    }

    // POST /Attendance/CheckOut
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var emp    = await _emp.GetByUserIdAsync(userId);
        if (emp is null) return RedirectToAction(nameof(All));

        await _act.CloseSessionAsync(emp.EmployeeId);
        var result = await _att.CheckOutAsync(emp.EmployeeId);

        TempData[result.Success ? "Success" : "Error"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    // GET /Attendance/All  --  admin and manager view
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> All()
    {
        IEnumerable<Models.Attendance> records;

        if (User.IsInRole("Admin"))
        {
            records = await _att.GetAllTodayAsync();
        }
        else
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var mgr    = await _emp.GetByUserIdAsync(userId);
            records    = mgr is null
                ? Enumerable.Empty<Models.Attendance>()
                : await _att.GetTeamTodayAsync(mgr.EmployeeId);
        }

        var rows = records.Select(a => new AttendanceRowVm
        {
            AttendanceId   = a.AttendanceId,
            EmployeeId     = a.EmployeeId,
            EmployeeName   = a.Employee.FullName,
            Department     = a.Employee.Department?.DepartmentName ?? "",
            AttendanceDate = a.AttendanceDate,
            CheckInTime    = a.CheckInTime,
            CheckOutTime   = a.CheckOutTime,
            Status         = a.AttendanceStatus.ToString(),
            HoursWorked    = a.CheckOutTime.HasValue
                ? Math.Round((a.CheckOutTime.Value - a.CheckInTime).TotalHours, 2)
                : (double?)null
        });

        return View(rows);
    }
}
