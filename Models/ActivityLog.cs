using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeTrackingSystem.Models;

public class ActivityLog
{
    public int ActivityLogId { get; set; }

    public int WorkSessionId { get; set; }

    [Required, MaxLength(50)]
    public string ActivityType { get; set; } = string.Empty;  // Active | Idle | Away

    public DateTime StartTime { get; set; }

    public DateTime EndTime { get; set; }

    /// <summary>Server-computed from StartTime/EndTime — never trusted from client.</summary>
    public int DurationInSeconds { get; set; }

    // Navigation
    [ForeignKey(nameof(WorkSessionId))]
    public WorkSession WorkSession { get; set; } = null!;
}

public enum ActivityType
{
    Active = 0,
    Idle   = 1,
    Away   = 2
}
