using EmployeeTrackingSystem.ViewModels;

namespace EmployeeTrackingSystem.Services;

public interface IReportService
{
    Task<AttendanceReportVm> GetAttendanceReportAsync(ReportFilterVm filter);
    Task<WorkHoursReportVm>  GetWorkHoursReportAsync(ReportFilterVm filter);
    Task<ActivityReportVm>   GetActivityReportAsync(ReportFilterVm filter);
    Task<byte[]>             ExportAttendanceCsvAsync(ReportFilterVm filter);
    Task<byte[]>             ExportWorkHoursCsvAsync(ReportFilterVm filter);
}
