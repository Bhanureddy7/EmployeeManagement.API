namespace EmployeeManagement.Models.DTOs.Dashboard;

public class DesignationEmployeeCountDto
{
    public int DesignationId { get; set; }

    public string DesignationTitle { get; set; } = string.Empty;

    public int EmployeeCount { get; set; }
}
