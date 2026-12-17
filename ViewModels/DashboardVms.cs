namespace EmployeeTrackingSystem.ViewModels;

public class AdminDashboardVm
{
    public int    TotalEmployees    { get; set; }
    public int    PresentToday      { get; set; }
    public int    AbsentToday       { get; set; }
    public int    ActiveNow         { get; set; }
    public int    IdleNow           { get; set; }
    public double TotalWorkHours    { get; set; }
    public double TotalActiveHours  { get; set; }
    public double TotalIdleHours    { get; set; }

    public IEnumerable<DeptCountVm>     DeptDistribution     { get; set; } = [];
    public IEnumerable<DailyCountVm>    WeeklyAttendance     { get; set; } = [];
    public IEnumerable<ActiveIdleVm>    ActiveIdleChart      { get; set; } = [];
    public IEnumerable<RecentStatusVm>  RecentEmployeeStatus { get; set; } = [];
    public IEnumerable<AttendanceRowVm> RecentAttendance     { get; set; } = [];
}

public class ManagerDashboardVm
{
    public int    TotalTeam     { get; set; }
    public int    PresentToday  { get; set; }
    public int    AbsentToday   { get; set; }
    public int    ActiveNow     { get; set; }
    public int    IdleNow       { get; set; }
    public double TeamWorkHours { get; set; }
    public IEnumerable<AttendanceRowVm> TeamAttendance { get; set; } = [];
    public IEnumerable<RecentStatusVm>  TeamStatus     { get; set; } = [];
}

public class EmployeeDashboardVm
{
    public string   EmployeeName    { get; set; } = string.Empty;
    public string   Department      { get; set; } = string.Empty;
    public bool     CheckedInToday  { get; set; }
    public double   TodayHours      { get; set; }
    public double   WeekHours       { get; set; }
    public int      MonthPresent    { get; set; }
    public string   CurrentActivity { get; set; } = "Inactive";
    public ActivitySummaryVm? ActivitySummary { get; set; }
    public IEnumerable<AttendanceRowVm> RecentAttendance { get; set; } = [];
}

public class DeptCountVm  { public string Dept { get; set; } = ""; public int Count { get; set; } }
public class DailyCountVm { public string Day  { get; set; } = ""; public int Count { get; set; } }
public class ActiveIdleVm { public string Day  { get; set; } = ""; public double ActiveHrs { get; set; } public double IdleHrs { get; set; } }
public class RecentStatusVm
{
    public int    EmployeeId   { get; set; }
    public string Name         { get; set; } = string.Empty;
    public string Department   { get; set; } = string.Empty;
    public string Status       { get; set; } = string.Empty;
    public string ActivityState { get; set; } = string.Empty;
    public DateTime? CheckIn   { get; set; }
}
