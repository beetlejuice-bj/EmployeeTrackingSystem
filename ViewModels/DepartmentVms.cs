using System.ComponentModel.DataAnnotations;

namespace EmployeeTrackingSystem.ViewModels;

public class DepartmentFormVm
{
    public int Id { get; set; }

    [Required, MaxLength(100)]
    [Display(Name = "Department Name")]
    public string DepartmentName { get; set; } = string.Empty;

    [MaxLength(500)]
    [Display(Name = "Description")]
    public string? Description { get; set; }
}

public class DepartmentListVm
{
    public int    DepartmentId   { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? Description   { get; set; }
    public int    EmployeeCount  { get; set; }
}
