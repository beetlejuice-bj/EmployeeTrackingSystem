using EmployeeTrackingSystem.Models;
using EmployeeTrackingSystem.ViewModels;

namespace EmployeeTrackingSystem.Services;

public interface IAttendanceService
{
    Task<Attendance?> GetTodayAsync(int employeeId);
    Task<CheckInResult> CheckInAsync(int employeeId);
    Task<CheckOutResult> CheckOutAsync(int employeeId);
    Task<IEnumerable<Attendance>> GetHistoryAsync(int employeeId, DateTime from, DateTime to);
    Task<IEnumerable<Attendance>> GetAllTodayAsync();
    Task<IEnumerable<Attendance>> GetTeamTodayAsync(int managerId);
}

public record CheckInResult(bool Success, string Message, Attendance? Record = null);
public record CheckOutResult(bool Success, string Message, Attendance? Record = null);
