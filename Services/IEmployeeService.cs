using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;

namespace EmployeeTrackingSystem.Services;

public interface IEmployeeService
{
    Task<(IEnumerable<EmployeeListItemVm> Items, int Total)> GetPagedAsync(
        string? search, int? deptId, bool? isActive, int page, int pageSize);
    Task<Employee?> GetByIdAsync(int id);
    Task<Employee?> GetByUserIdAsync(string userId);
    Task<Employee> CreateAsync(EmployeeFormVm vm);
    Task<bool> UpdateAsync(int id, EmployeeFormVm vm);
    Task<bool> SetActiveAsync(int id, bool active);
    Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    Task<IEnumerable<Employee>> GetSubordinatesAsync(int managerId);
    Task<IEnumerable<Employee>> GetAllActiveAsync();
}
