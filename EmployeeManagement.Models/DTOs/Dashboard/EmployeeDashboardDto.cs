using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.Models.DTOs.Dashboard;

public class EmployeeDashboardDto
{
    public bool HasLinkedEmployee { get; set; }

    public int Id { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string WorkEmail { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public string DepartmentName { get; set; } = string.Empty;

    public string DesignationTitle { get; set; } = string.Empty;

    public int? ManagerId { get; set; }

    public string? ManagerName { get; set; }

    public EmployeeStatus Status { get; set; }

    public DateTime DateOfJoining { get; set; }

    public DateTime? DateOfBirth { get; set; }
}
