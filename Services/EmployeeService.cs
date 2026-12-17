using EmployeeTrackingSystem.Data;
using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EmployeeTrackingSystem.Services;

public class EmployeeService : IEmployeeService
{
    private readonly ApplicationDbContext _ctx;
    private readonly UserManager<ApplicationUser> _um;
    private readonly ILogger<EmployeeService> _log;

    public EmployeeService(ApplicationDbContext ctx,
                           UserManager<ApplicationUser> um,
                           ILogger<EmployeeService> log)
    {
        _ctx = ctx; _um = um; _log = log;
    }

    public async Task<(IEnumerable<EmployeeListItemVm> Items, int Total)> GetPagedAsync(
        string? search, int? deptId, bool? isActive, int page, int pageSize)
    {
        var q = _ctx.Employees
            .Include(e => e.Department)
            .Include(e => e.Manager)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            q = q.Where(e => e.FullName.Contains(search) || e.Email.Contains(search));
        if (deptId.HasValue)
            q = q.Where(e => e.DepartmentId == deptId.Value);
        if (isActive.HasValue)
            q = q.Where(e => e.IsActive == isActive.Value);

        var total = await q.CountAsync();
        var items = await q
            .OrderBy(e => e.FullName)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EmployeeListItemVm
            {
                EmployeeId     = e.EmployeeId,
                FullName       = e.FullName,
                Email          = e.Email,
                PhoneNumber    = e.PhoneNumber,
                DepartmentName = e.Department.DepartmentName,
                ManagerName    = e.Manager != null ? e.Manager.FullName : null,
                IsActive       = e.IsActive,
                DateOfJoining  = e.DateOfJoining
            })
            .ToListAsync();

        return (items, total);
    }

    public async Task<Employee?> GetByIdAsync(int id) =>
        await _ctx.Employees
            .Include(e => e.Department)
            .Include(e => e.Manager)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeId == id);

    public async Task<Employee?> GetByUserIdAsync(string userId) =>
        await _ctx.Employees
            .Include(e => e.Department)
            .Include(e => e.Manager)
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.UserId == userId);

    public async Task<Employee> CreateAsync(EmployeeFormVm vm)
    {
        // Create Identity user
        var appUser = new ApplicationUser
        {
            UserName       = vm.Email,
            Email          = vm.Email,
            EmailConfirmed = true
        };
        var pwd    = vm.Password ?? "Employee@12345";
        var result = await _um.CreateAsync(appUser, pwd);
        if (!result.Succeeded)
            throw new InvalidOperationException(
                string.Join(", ", result.Errors.Select(e => e.Description)));

        await _um.AddToRoleAsync(appUser, "Employee");

        var emp = new Employee
        {
            FullName      = vm.FullName,
            Email         = vm.Email,
            PhoneNumber   = vm.PhoneNumber,
            DepartmentId  = vm.DepartmentId,
            ManagerId     = vm.ManagerId,
            DateOfJoining = vm.DateOfJoining.ToUniversalTime(),
            IsActive      = vm.IsActive,
            CreatedAt     = DateTime.UtcNow,
            UserId        = appUser.Id
        };

        _ctx.Employees.Add(emp);
        await _ctx.SaveChangesAsync();

        appUser.EmployeeId = emp.EmployeeId;
        await _um.UpdateAsync(appUser);

        _log.LogInformation("Employee created: {Name} ({Id})", emp.FullName, emp.EmployeeId);
        return emp;
    }

    public async Task<bool> UpdateAsync(int id, EmployeeFormVm vm)
    {
        var emp = await _ctx.Employees.FindAsync(id);
        if (emp is null) return false;

        emp.FullName      = vm.FullName;
        emp.PhoneNumber   = vm.PhoneNumber;
        emp.DepartmentId  = vm.DepartmentId;
        emp.ManagerId     = vm.ManagerId;
        emp.DateOfJoining = vm.DateOfJoining.ToUniversalTime();
        emp.IsActive      = vm.IsActive;

        // Update email on both Employee and Identity user
        if (emp.Email != vm.Email)
        {
            emp.Email = vm.Email;
            if (emp.UserId is not null)
            {
                var user = await _um.FindByIdAsync(emp.UserId);
                if (user is not null)
                {
                    user.UserName          = vm.Email;
                    user.Email             = vm.Email;
                    user.NormalizedEmail   = vm.Email.ToUpperInvariant();
                    user.NormalizedUserName = vm.Email.ToUpperInvariant();
                    await _um.UpdateAsync(user);
                }
            }
        }

        await _ctx.SaveChangesAsync();
        _log.LogInformation("Employee updated: {Id}", id);
        return true;
    }

    public async Task<bool> SetActiveAsync(int id, bool active)
    {
        var emp = await _ctx.Employees.FindAsync(id);
        if (emp is null) return false;
        emp.IsActive = active;
        await _ctx.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
    {
        var q = _ctx.Employees.Where(e => e.Email == email);
        if (excludeId.HasValue) q = q.Where(e => e.EmployeeId != excludeId.Value);
        return await q.AnyAsync();
    }

    public async Task<IEnumerable<Employee>> GetSubordinatesAsync(int managerId) =>
        await _ctx.Employees
            .Where(e => e.ManagerId == managerId && e.IsActive)
            .AsNoTracking()
            .ToListAsync();

    public async Task<IEnumerable<Employee>> GetAllActiveAsync() =>
        await _ctx.Employees
            .Include(e => e.Department)
            .Where(e => e.IsActive)
            .OrderBy(e => e.FullName)
            .AsNoTracking()
            .ToListAsync();
}
