using EmployeeTrackingSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EmployeeTrackingSystem.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly IDashboardService  _dash;
    private readonly IEmployeeService   _emp;

    public DashboardController(IDashboardService dash, IEmployeeService emp)
    {
        _dash = dash; _emp = emp;
    }

    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        if (User.IsInRole("Admin"))
            return View("Admin", await _dash.GetAdminDashboardAsync());

        var employee = await _emp.GetByUserIdAsync(userId);
        if (employee is null) return View("Employee", new ViewModels.EmployeeDashboardVm());

        if (User.IsInRole("Manager"))
            return View("Manager", await _dash.GetManagerDashboardAsync(employee.EmployeeId));

        return View("Employee", await _dash.GetEmployeeDashboardAsync(employee.EmployeeId));
    }

    // Admin dashboard with filter
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Admin(DateTime? date, int? deptId)
    {
        var vm = await _dash.GetAdminDashboardAsync(date, deptId);
        return View(vm);
    }
}
