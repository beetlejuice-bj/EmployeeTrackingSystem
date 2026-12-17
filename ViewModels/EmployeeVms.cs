using System.ComponentModel.DataAnnotations;

namespace EmployeeTrackingSystem.ViewModels;

public class EmployeeListItemVm
{
    public int    EmployeeId   { get; set; }
    public string FullName     { get; set; } = string.Empty;
    public string Email        { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? ManagerName { get; set; }
    public bool   IsActive     { get; set; }
    public DateTime DateOfJoining { get; set; }
}

public class EmployeePagedVm
{
    public IEnumerable<EmployeeListItemVm> Items { get; set; } = [];
    public int    TotalCount  { get; set; }
    public int    Page        { get; set; }
    public int    PageSize    { get; set; }
    public int    TotalPages  => (int)Math.Ceiling((double)TotalCount / PageSize);
    public string? Search     { get; set; }
    public int?   DeptFilter  { get; set; }
    public bool?  ActiveFilter { get; set; }
}

public class EmployeeFormVm
{
    public int Id { get; set; }

    [Required, MaxLength(150)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(200)]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [MaxLength(20)]
    [Display(Name = "Phone")]
    public string? PhoneNumber { get; set; }

    [Required]
    [Display(Name = "Department")]
    public int DepartmentId { get; set; }

    [Display(Name = "Manager")]
    public int? ManagerId { get; set; }

    [Required]
    [Display(Name = "Date of Joining")]
    public DateTime DateOfJoining { get; set; } = DateTime.Today;

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    // Password only used on create
    [MinLength(8)]
    [Display(Name = "Password")]
    public string? Password { get; set; }
}

public class EmployeeProfileVm
{
    public int    EmployeeId     { get; set; }
    public string FullName       { get; set; } = string.Empty;
    public string Email          { get; set; } = string.Empty;
    public string? PhoneNumber   { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? ManagerName   { get; set; }
    public bool   IsActive       { get; set; }
    public DateTime DateOfJoining { get; set; }
    public string? Role          { get; set; }

    public int TotalDaysPresent  { get; set; }
    public double AvgWorkHours   { get; set; }
}
