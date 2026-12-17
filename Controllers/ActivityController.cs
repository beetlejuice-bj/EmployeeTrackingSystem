using EmployeeTrackingSystem.Services;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace EmployeeTrackingSystem.Controllers;

[Authorize]
public class ActivityController : Controller
{
    private readonly IActivityService   _act;
    private readonly IEmployeeService   _emp;
    private readonly IDashboardService  _dash;
    private readonly IDepartmentService _dept;

    public ActivityController(IActivityService act, IEmployeeService emp,
                              IDashboardService dash, IDepartmentService dept)
    {
        _act = act; _emp = emp; _dash = dash; _dept = dept;
    }

    // GET /Activity
    // Admins/managers who have no Employee row are redirected to Monitor.
    // Employees see their own personal activity page.
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole("Admin"))
            return RedirectToAction(nameof(Monitor));

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var emp    = await _emp.GetByUserIdAsync(userId);

        if (emp is null && User.IsInRole("Manager"))
            return RedirectToAction(nameof(Monitor));

        if (emp is null)
        {
            return View("NoProfile");
        }

        var vm = await _act.GetSessionSummaryAsync(emp.EmployeeId);
        return View(vm);
    }

    // GET /Activity/Monitor  --  admin / manager see ALL employees
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Monitor(int? deptId)
    {
        // Managers see only their own department's staff
        if (User.IsInRole("Manager") && !User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var mgr    = await _emp.GetByUserIdAsync(userId);
            var vm2    = await _dash.GetAdminActivityAsync(mgr?.DepartmentId);
            return View(vm2);
        }

        var depts = await _dept.GetAllAsync();
        ViewBag.Departments = new SelectList(depts, "DepartmentId", "DepartmentName");

        var vm = await _dash.GetAdminActivityAsync(deptId);
        vm.FilterDept = deptId?.ToString();
        return View(vm);
    }

    // GET /Activity/EmployeeDetail/5  --  admin/manager drill-down
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> EmployeeDetail(int id)
    {
        // IDOR: managers can only view their own team
        if (User.IsInRole("Manager") && !User.IsInRole("Admin"))
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var mgr    = await _emp.GetByUserIdAsync(userId);
            if (mgr is not null)
            {
                var subs = await _emp.GetSubordinatesAsync(mgr.EmployeeId);
                if (!subs.Any(s => s.EmployeeId == id)) return Forbid();
            }
        }

        var emp = await _emp.GetByIdAsync(id);
        if (emp is null) return NotFound();

        var vm = await _act.GetSessionSummaryAsync(id);
        ViewBag.EmployeeName = emp.FullName;
        ViewBag.Department   = emp.Department?.DepartmentName ?? "";
        ViewBag.EmployeeId   = id;
        return View(vm);
    }

    // POST /Activity/Heartbeat  --  browser sends every 30 s
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Heartbeat([FromBody] HeartbeatRequest req)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var emp    = await _emp.GetByUserIdAsync(userId);
        if (emp is null) return Ok(new { ok = false, reason = "no_profile" });

        await _act.RecordHeartbeatAsync(emp.EmployeeId, req.Type ?? "Active");
        return Ok(new { ok = true });
    }

    // GET /Activity/Summary  --  JSON refresh for the KPI cards
    [HttpGet]
    public async Task<IActionResult> Summary()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var emp    = await _emp.GetByUserIdAsync(userId);
        if (emp is null) return Ok(new ActivitySummaryVm());

        var vm = await _act.GetSessionSummaryAsync(emp.EmployeeId);
        return Json(vm);
    }
}

public class HeartbeatRequest
{
    public string? Type { get; set; }
}
