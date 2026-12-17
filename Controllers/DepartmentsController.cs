using EmployeeTrackingSystem.Services;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace EmployeeTrackingSystem.Controllers;

[Authorize(Roles = "Admin")]
public class DepartmentsController : Controller
{
    private readonly IDepartmentService _dept;
    private readonly IAuditService      _audit;

    public DepartmentsController(IDepartmentService dept, IAuditService audit)
    {
        _dept = dept; _audit = audit;
    }

    public async Task<IActionResult> Index()
    {
        var depts = await _dept.GetAllAsync();
        var vms   = depts.Select(d => new DepartmentListVm
        {
            DepartmentId   = d.DepartmentId,
            DepartmentName = d.DepartmentName,
            Description    = d.Description,
            EmployeeCount  = d.Employees.Count
        });
        return View(vms);
    }

    [HttpGet]
    public IActionResult Create() => View(new DepartmentFormVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentFormVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        if (await _dept.NameExistsAsync(vm.DepartmentName))
        {
            ModelState.AddModelError("DepartmentName", "Name already exists.");
            return View(vm);
        }
        var d = await _dept.CreateAsync(vm);
        await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
            "CreateDepartment", "Department", d.DepartmentName);
        TempData["Success"] = "Department created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var d = await _dept.GetByIdAsync(id);
        if (d is null) return NotFound();
        return View(new DepartmentFormVm { Id = d.DepartmentId, DepartmentName = d.DepartmentName, Description = d.Description });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DepartmentFormVm vm)
    {
        if (!ModelState.IsValid) return View(vm);
        if (await _dept.NameExistsAsync(vm.DepartmentName, id))
        {
            ModelState.AddModelError("DepartmentName", "Name already used by another department.");
            return View(vm);
        }
        if (!await _dept.UpdateAsync(id, vm)) return NotFound();
        await _audit.LogAsync(User.FindFirstValue(ClaimTypes.NameIdentifier),
            "UpdateDepartment", "Department", vm.DepartmentName);
        TempData["Success"] = "Department updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var ok = await _dept.DeleteAsync(id);
        TempData[ok ? "Success" : "Error"] = ok
            ? "Department deleted."
            : "Cannot delete a department with active employees.";
        return RedirectToAction(nameof(Index));
    }
}
