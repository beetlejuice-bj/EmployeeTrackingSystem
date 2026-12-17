using System.ComponentModel.DataAnnotations;

namespace EmployeeTrackingSystem.Models;

public class AuditLog
{
    public int AuditLogId { get; set; }

    [MaxLength(450)]
    public string? UserId { get; set; }

    [Required, MaxLength(500)]
    public string Action { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? EntityName { get; set; }

    [MaxLength(2000)]
    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
