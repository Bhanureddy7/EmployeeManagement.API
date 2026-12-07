namespace EmployeeManagement.Models.DTOs.Dashboard;

public class RecentEmployeeDto
{
    public int Id { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string EmployeeName { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string DesignationTitle { get; set; } = string.Empty;

    public DateTime DateOfJoining { get; set; }
}
