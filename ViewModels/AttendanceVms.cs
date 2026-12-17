using EmployeeTrackingSystem.Models;

namespace EmployeeTrackingSystem.ViewModels;

public class AttendanceDashboardVm
{
    public Attendance? TodayRecord     { get; set; }
    public bool        CanCheckIn      { get; set; }
    public bool        CanCheckOut     { get; set; }
    public string      CurrentStatus   { get; set; } = "Not checked in";
    public IEnumerable<Attendance> History { get; set; } = [];
    public int         WeekPresent     { get; set; }
    public int         WeekAbsent      { get; set; }
    public double      WeekTotalHours  { get; set; }
}

public class AttendanceRowVm
{
    public int      AttendanceId   { get; set; }
    public int      EmployeeId     { get; set; }
    public string   EmployeeName   { get; set; } = string.Empty;
    public string   Department     { get; set; } = string.Empty;
    public DateTime AttendanceDate { get; set; }
    public DateTime CheckInTime    { get; set; }
    public DateTime? CheckOutTime  { get; set; }
    public string   Status         { get; set; } = string.Empty;
    public double?  HoursWorked    { get; set; }
}
