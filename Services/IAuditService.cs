namespace EmployeeTrackingSystem.Services;

public interface IAuditService
{
    Task LogAsync(string? userId, string action, string? entityName = null, string? details = null);
}
