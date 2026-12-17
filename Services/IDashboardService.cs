using EmployeeTrackingSystem.ViewModels;

namespace EmployeeTrackingSystem.Services;

public interface IDashboardService
{
    Task<AdminDashboardVm>  GetAdminDashboardAsync(DateTime? date = null, int? deptId = null);
    Task<ManagerDashboardVm> GetManagerDashboardAsync(int managerId);
    Task<EmployeeDashboardVm> GetEmployeeDashboardAsync(int employeeId);
    Task<AdminActivityVm>   GetAdminActivityAsync(int? deptId = null);
}
