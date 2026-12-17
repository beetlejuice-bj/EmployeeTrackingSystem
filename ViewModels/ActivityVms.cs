namespace EmployeeTrackingSystem.ViewModels;

public class ActivitySummaryVm
{
    public int    WorkSessionId     { get; set; }
    public bool   SessionOpen       { get; set; }
    public string CurrentState      { get; set; } = "Inactive";
    public double TotalMinutes      { get; set; }
    public double ActiveMinutes     { get; set; }
    public double IdleMinutes       { get; set; }
    public double AwayMinutes       { get; set; }
    public DateTime? SessionStart   { get; set; }
    public IEnumerable<ActivityTimelineItem> Timeline { get; set; } = [];
}

public class ActivityTimelineItem
{
    public string   Type      { get; set; } = string.Empty;
    public DateTime Start     { get; set; }
    public DateTime End       { get; set; }
    public int      Seconds   { get; set; }
}
