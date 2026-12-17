using EmployeeTrackingSystem.Services;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace EmployeeTrackingSystem.Controllers;

[Authorize(Roles = "Admin,Manager")]
public class ReportsController : Controller
{
    private readonly IReportService     _rpt;
    private readonly IEmployeeService   _emp;
    private readonly IDepartmentService _dept;

    public ReportsController(IReportService rpt, IEmployeeService emp, IDepartmentService dept)
    {
        _rpt = rpt; _emp = emp; _dept = dept;
    }

    public IActionResult Index() => View();

    // ── Attendance Report ────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Attendance(ReportFilterVm? f)
    {
        f ??= new ReportFilterVm();
        await ApplyManagerScopeAsync(f);
        await PopulateDropdownsAsync();
        var vm = await _rpt.GetAttendanceReportAsync(f);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ExportAttendance(ReportFilterVm f)
    {
        await ApplyManagerScopeAsync(f);
        var bytes = await _rpt.ExportAttendanceCsvAsync(f);
        return File(bytes, "text/csv", $"attendance_{f.From:yyyyMMdd}_{f.To:yyyyMMdd}.csv");
    }

    // ── Work Hours Report ────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> WorkHours(ReportFilterVm? f)
    {
        f ??= new ReportFilterVm();
        await ApplyManagerScopeAsync(f);
        await PopulateDropdownsAsync();
        var vm = await _rpt.GetWorkHoursReportAsync(f);
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> ExportWorkHours(ReportFilterVm f)
    {
        await ApplyManagerScopeAsync(f);
        var bytes = await _rpt.ExportWorkHoursCsvAsync(f);
        return File(bytes, "text/csv", $"workhours_{f.From:yyyyMMdd}_{f.To:yyyyMMdd}.csv");
    }

    // ── Activity Report ──────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> Activity(ReportFilterVm? f)
    {
        f ??= new ReportFilterVm();
        await ApplyManagerScopeAsync(f);
        await PopulateDropdownsAsync();
        var vm = await _rpt.GetActivityReportAsync(f);
        return View(vm);
    }

    // Restrict managers to their own team
    private async Task ApplyManagerScopeAsync(ReportFilterVm f)
    {
        if (!User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var mgr    = await _emp.GetByUserIdAsync(userId);
            if (mgr is not null)
            {
                var subs = await _emp.GetSubordinatesAsync(mgr.EmployeeId);
                // If no specific employee is selected, leave f.EmployeeId null
                // but filter at service level — service already limits to their team
                // Here we just ensure they can't pass a different employee ID
                if (f.EmployeeId.HasValue)
                {
                    var allowed = subs.Any(s => s.EmployeeId == f.EmployeeId.Value);
                    if (!allowed) f.EmployeeId = null;
                }
            }
        }
    }

    private async Task PopulateDropdownsAsync()
    {
        var depts = await _dept.GetAllAsync();
        ViewBag.Departments = new SelectList(depts, "DepartmentId", "DepartmentName");

        var emps = await _emp.GetAllActiveAsync();
        ViewBag.Employees = new SelectList(emps, "EmployeeId", "FullName");
    }
}
