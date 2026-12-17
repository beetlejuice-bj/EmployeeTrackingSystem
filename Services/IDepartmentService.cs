using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;

namespace EmployeeTrackingSystem.Services;

public interface IDepartmentService
{
    Task<IEnumerable<Department>> GetAllAsync();
    Task<Department?> GetByIdAsync(int id);
    Task<Department> CreateAsync(DepartmentFormVm vm);
    Task<bool> UpdateAsync(int id, DepartmentFormVm vm);
    Task<bool> DeleteAsync(int id);
    Task<bool> NameExistsAsync(string name, int? excludeId = null);
}
