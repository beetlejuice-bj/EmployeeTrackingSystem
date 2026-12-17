using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeTrackingSystem.Models;

public class Attendance
{
    public int AttendanceId { get; set; }

    public int EmployeeId { get; set; }

    public DateTime CheckInTime { get; set; }

    public DateTime? CheckOutTime { get; set; }

    /// <summary>Date portion only (UTC) — used for the unique-per-day index.</summary>
    public DateTime AttendanceDate { get; set; }

    public AttendanceStatus AttendanceStatus { get; set; } = AttendanceStatus.Present;

    // Navigation
    [ForeignKey(nameof(EmployeeId))]
    public Employee Employee { get; set; } = null!;

    // Computed helper (not stored)
    [NotMapped]
    public TimeSpan? WorkedDuration =>
        CheckOutTime.HasValue ? CheckOutTime.Value - CheckInTime : (TimeSpan?)null;
}

public enum AttendanceStatus
{
    Present = 0,
    Absent  = 1,
    Late    = 2,
    HalfDay = 3,
    OnLeave = 4
}
