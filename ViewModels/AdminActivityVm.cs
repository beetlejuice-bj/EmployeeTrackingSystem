namespace EmployeeTrackingSystem.ViewModels;

public class AdminActivityVm
{
    public IEnumerable<EmployeeActivityRowVm> Employees { get; set; } = [];
    public string? FilterDept { get; set; }
}

public class EmployeeActivityRowVm
{
    public int     EmployeeId     { get; set; }
    public string  FullName       { get; set; } = string.Empty;
    public string  Department     { get; set; } = string.Empty;
    public bool    CheckedIn      { get; set; }
    public DateTime? CheckInTime  { get; set; }
    public string  ActivityState  { get; set; } = "Offline";
    public double  ActiveMinutes  { get; set; }
    public double  IdleMinutes    { get; set; }
    public double  AwayMinutes    { get; set; }
    public double  TotalMinutes   { get; set; }
    public bool    SessionOpen    { get; set; }
}
