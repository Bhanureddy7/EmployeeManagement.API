using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.Models.DTOs.Employees;

public class EmployeeResponseDto
{
    public int Id { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string WorkEmail { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public DateTime? DateOfBirth { get; set; }

    public DateTime DateOfJoining { get; set; }

    public EmployeeStatus Status { get; set; }

    public int DepartmentId { get; set; }

    public string? DepartmentName { get; set; }

    public int DesignationId { get; set; }

    public string? DesignationTitle { get; set; }

    public int? ManagerId { get; set; }

    public string? ManagerName { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
