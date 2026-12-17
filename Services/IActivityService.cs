using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;

namespace EmployeeTrackingSystem.Services;

public interface IActivityService
{
    Task<WorkSession?> GetOpenSessionAsync(int employeeId);
    Task<WorkSession> StartSessionAsync(int employeeId);
    Task<WorkSession?> CloseSessionAsync(int employeeId);
    Task RecordHeartbeatAsync(int employeeId, string activityType);
    Task<ActivitySummaryVm> GetSessionSummaryAsync(int employeeId);
}
