using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeTrackingSystem.Models;

public class WorkSession
{
    public int WorkSessionId { get; set; }

    public int EmployeeId { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime? EndTime { get; set; }

    public SessionStatus SessionStatus { get; set; } = SessionStatus.Open;

    // Navigation
    [ForeignKey(nameof(EmployeeId))]
    public Employee Employee { get; set; } = null!;

    public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();

    [NotMapped]
    public TimeSpan TotalDuration =>
        EndTime.HasValue ? EndTime.Value - StartTime : DateTime.UtcNow - StartTime;
}

public enum SessionStatus
{
    Open   = 0,
    Closed = 1
}
