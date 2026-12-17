using System.ComponentModel.DataAnnotations;

namespace EmployeeTrackingSystem.ViewModels;

public class ReportFilterVm
{
    [Display(Name = "From")]
    public DateTime From { get; set; } = DateTime.Today.AddDays(-30);

    [Display(Name = "To")]
    public DateTime To { get; set; } = DateTime.Today;

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Employee")]
    public int? EmployeeId { get; set; }

    [Display(Name = "Status")]
    public string? Status { get; set; }
}

public class AttendanceReportVm
{
    public ReportFilterVm Filter { get; set; } = new();
    public IEnumerable<AttendanceRowVm> Rows { get; set; } = [];
    public int    TotalDays     { get; set; }
    public int    TotalPresent  { get; set; }
    public int    TotalAbsent   { get; set; }
    public int    TotalLate     { get; set; }
    public double TotalHours    { get; set; }
    public double AvgHoursPerDay { get; set; }
}

public class WorkHoursReportVm
{
    public ReportFilterVm Filter { get; set; } = new();
    public IEnumerable<WorkHoursRowVm> Rows { get; set; } = [];
    public double TotalHours    { get; set; }
    public double AvgDailyHours { get; set; }
}

public class WorkHoursRowVm
{
    public string   EmployeeName { get; set; } = string.Empty;
    public string   Department   { get; set; } = string.Empty;
    public DateTime Date         { get; set; }
    public double   Hours        { get; set; }
    public bool     IsComplete   { get; set; }
}

public class ActivityReportVm
{
    public ReportFilterVm Filter { get; set; } = new();
    public IEnumerable<ActivityRowVm> Rows { get; set; } = [];
    public double TotalActiveHours { get; set; }
    public double TotalIdleHours   { get; set; }
    public double TotalAwayHours   { get; set; }
}

public class ActivityRowVm
{
    public string   EmployeeName  { get; set; } = string.Empty;
    public string   Department    { get; set; } = string.Empty;
    public DateTime Date          { get; set; }
    public double   ActiveHours   { get; set; }
    public double   IdleHours     { get; set; }
    public double   AwayHours     { get; set; }
    public double   TotalHours    { get; set; }
}
