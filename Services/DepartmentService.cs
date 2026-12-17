using EmployeeTrackingSystem.Data;
using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace EmployeeTrackingSystem.Services;

public class DepartmentService : IDepartmentService
{
    private readonly ApplicationDbContext _ctx;
    public DepartmentService(ApplicationDbContext ctx) => _ctx = ctx;

    public async Task<IEnumerable<Department>> GetAllAsync() =>
        await _ctx.Departments.Include(d => d.Employees).AsNoTracking().OrderBy(d => d.DepartmentName).ToListAsync();

    public async Task<Department?> GetByIdAsync(int id) =>
        await _ctx.Departments.Include(d => d.Employees).AsNoTracking().FirstOrDefaultAsync(d => d.DepartmentId == id);

    public async Task<Department> CreateAsync(DepartmentFormVm vm)
    {
        var dept = new Department { DepartmentName = vm.DepartmentName, Description = vm.Description };
        _ctx.Departments.Add(dept);
        await _ctx.SaveChangesAsync();
        return dept;
    }

    public async Task<bool> UpdateAsync(int id, DepartmentFormVm vm)
    {
        var dept = await _ctx.Departments.FindAsync(id);
        if (dept is null) return false;
        dept.DepartmentName = vm.DepartmentName;
        dept.Description    = vm.Description;
        await _ctx.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var dept = await _ctx.Departments.Include(d => d.Employees).FirstOrDefaultAsync(d => d.DepartmentId == id);
        if (dept is null) return false;
        if (dept.Employees.Any()) return false; // cannot delete non-empty department
        _ctx.Departments.Remove(dept);
        await _ctx.SaveChangesAsync();
        return true;
    }

    public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
    {
        var q = _ctx.Departments.Where(d => d.DepartmentName == name);
        if (excludeId.HasValue) q = q.Where(d => d.DepartmentId != excludeId.Value);
        return await q.AnyAsync();
    }
}
