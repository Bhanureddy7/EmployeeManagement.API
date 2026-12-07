namespace EmployeeManagement.Models.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public int TotalEmployees { get; set; }

    public int ActiveEmployees { get; set; }

    public int InactiveEmployees { get; set; }

    public int OnLeaveEmployees { get; set; }

    public int TerminatedEmployees { get; set; }

    public int NewJoinersCount { get; set; }

    public int TotalDepartments { get; set; }

    public int TotalDesignations { get; set; }
}
