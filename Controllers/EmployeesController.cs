using EmployeeTrackingSystem.Services;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace EmployeeTrackingSystem.Controllers;

[Authorize]
public class EmployeesController : Controller
{
    private readonly IEmployeeService   _emp;
    private readonly IDepartmentService _dept;
    private readonly IAuditService      _audit;

    public EmployeesController(IEmployeeService emp, IDepartmentService dept, IAuditService audit)
    {
        _emp = emp; _dept = dept; _audit = audit;
    }

    // GET /Employees
    public async Task<IActionResult> Index(string? search, int? deptId, bool? isActive, int page = 1)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Managers see only their subordinates
        if (User.IsInRole("Manager") && !User.IsInRole("Admin"))
        {
            var mgr = await _emp.GetByUserIdAsync(userId);
            if (mgr is null) return Forbid();
            var subs = await _emp.GetSubordinatesAsync(mgr.EmployeeId);
            var vm2 = new EmployeePagedVm
            {
                Items      = subs.Select(e => new EmployeeListItemVm
                {
                    EmployeeId     = e.EmployeeId,
                    FullName       = e.FullName,
                    Email          = e.Email,
                    PhoneNumber    = e.PhoneNumber,
                    DepartmentName = e.Department?.DepartmentName ?? "",
                    IsActive       = e.IsActive,
                    DateOfJoining  = e.DateOfJoining
                }),
                TotalCount = subs.Count(),
                Page       = 1,
                PageSize   = 50
            };
            return View(vm2);
        }

        // Employees see only themselves
        if (User.IsInRole("Employee") && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            var self = await _emp.GetByUserIdAsync(userId);
            if (self is null) return Forbid();
            return RedirectToAction(nameof(Details), new { id = self.EmployeeId });
        }

        const int pageSize = 10;
        var (items, total) = await _emp.GetPagedAsync(search, deptId, isActive, page, pageSize);

        var depts = await _dept.GetAllAsync();
        ViewBag.Departments = new SelectList(depts, "DepartmentId", "DepartmentName");

        return View(new EmployeePagedVm
        {
            Items       = items,
            TotalCount  = total,
            Page        = page,
            PageSize    = pageSize,
            Search      = search,
            DeptFilter  = deptId,
            ActiveFilter = isActive
        });
    }

    // GET /Employees/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var emp    = await _emp.GetByIdAsync(id);
        if (emp is null) return NotFound();

        // IDOR protection: employees can only see themselves
        if (User.IsInRole("Employee") && !User.IsInRole("Admin") && !User.IsInRole("Manager"))
        {
            var self = await _emp.GetByUserIdAsync(userId);
            if (self?.EmployeeId != id) return Forbid();
        }

        return View(new EmployeeProfileVm
        {
            EmployeeId     = emp.EmployeeId,
            FullName       = emp.FullName,
            Email          = emp.Email,
            PhoneNumber    = emp.PhoneNumber,
            DepartmentName = emp.Department?.DepartmentName ?? "",
            ManagerName    = emp.Manager?.FullName,
            IsActive       = emp.IsActive,
            DateOfJoining  = emp.DateOfJoining
        });
    }

    // GET /Employees/Create
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create()
    {
        await PopulateDropdownsAsync();
        return View(new EmployeeFormVm { DateOfJoining = DateTime.Today, IsActive = true });
    }

    // POST /Employees/Create
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(EmployeeFormVm vm)
    {
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync();
            return View(vm);
        }

        if (await _emp.EmailExistsAsync(vm.Email))
        {
            ModelState.AddModelError("Email", "An employee with this email already exists.");
            await PopulateDropdownsAsync();
            return View(vm);
        }

        try
        {
            var emp = await _emp.CreateAsync(vm);
            await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
                "CreateEmployee", "Employee", $"Created: {emp.FullName}");
            TempData["Success"] = $"Employee '{emp.FullName}' created successfully.";
            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("", ex.Message);
            await PopulateDropdownsAsync();
            return View(vm);
        }
    }

    // GET /Employees/Edit/5
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var emp = await _emp.GetByIdAsync(id);
        if (emp is null) return NotFound();

        await PopulateDropdownsAsync(id);
        return View(new EmployeeFormVm
        {
            Id            = emp.EmployeeId,
            FullName      = emp.FullName,
            Email         = emp.Email,
            PhoneNumber   = emp.PhoneNumber,
            DepartmentId  = emp.DepartmentId,
            ManagerId     = emp.ManagerId,
            DateOfJoining = emp.DateOfJoining,
            IsActive      = emp.IsActive
        });
    }

    // POST /Employees/Edit/5
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id, EmployeeFormVm vm)
    {
        if (id != vm.Id) return BadRequest();
        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(id);
            return View(vm);
        }

        if (await _emp.EmailExistsAsync(vm.Email, id))
        {
            ModelState.AddModelError("Email", "Email already used by another employee.");
            await PopulateDropdownsAsync(id);
            return View(vm);
        }

        if (!await _emp.UpdateAsync(id, vm)) return NotFound();

        await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
            "UpdateEmployee", "Employee", $"Updated: {vm.FullName}");
        TempData["Success"] = "Employee updated.";
        return RedirectToAction(nameof(Index));
    }

    // POST /Employees/SetActive
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetActive(int id, bool active)
    {
        if (!await _emp.SetActiveAsync(id, active)) return NotFound();
        await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
            active ? "ActivateEmployee" : "DeactivateEmployee", "Employee", $"Id={id}");
        TempData["Success"] = active ? "Employee activated." : "Employee deactivated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdownsAsync(int? excludeEmpId = null)
    {
        var depts = await _dept.GetAllAsync();
        ViewBag.Departments = new SelectList(depts, "DepartmentId", "DepartmentName");

        var all = await _emp.GetAllActiveAsync();
        if (excludeEmpId.HasValue)
            all = all.Where(e => e.EmployeeId != excludeEmpId.Value).ToList();
        ViewBag.Managers = new SelectList(all, "EmployeeId", "FullName");
    }
}
