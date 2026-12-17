using EmployeeTrackingSystem.Data;
using EmployeeTrackingSystem.Models;

namespace EmployeeTrackingSystem.Services;

public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _ctx;
    public AuditService(ApplicationDbContext ctx) => _ctx = ctx;

    public async Task LogAsync(string? userId, string action,
                               string? entityName = null, string? details = null)
    {
        _ctx.AuditLogs.Add(new AuditLog
        {
            UserId     = userId,
            Action     = action,
            EntityName = entityName,
            Details    = details,
            CreatedAt  = DateTime.UtcNow
        });
        await _ctx.SaveChangesAsync();
    }
}
