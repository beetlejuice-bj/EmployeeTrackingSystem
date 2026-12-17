using Microsoft.AspNetCore.Identity;

namespace EmployeeTrackingSystem.Models;

/// <summary>
/// Extends IdentityUser with a link back to the Employee profile.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>Nullable — the admin/seed account may not have an Employee row.</summary>
    public int? EmployeeId { get; set; }

    public Employee? Employee { get; set; }
}
