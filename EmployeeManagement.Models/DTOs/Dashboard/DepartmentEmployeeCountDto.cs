namespace EmployeeManagement.Models.DTOs.Dashboard;

public class DepartmentEmployeeCountDto
{
    public int DepartmentId { get; set; }

    public string DepartmentName { get; set; } = string.Empty;

    public int EmployeeCount { get; set; }
}
