using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.Models.DTOs.Dashboard;

public class ManagerDashboardDto
{
    public bool HasLinkedEmployee { get; set; }

    public int TeamSize { get; set; }

    public int ActiveTeamMembers { get; set; }

    public int OnLeaveTeamMembers { get; set; }

    public int InactiveTeamMembers { get; set; }

    public int TerminatedTeamMembers { get; set; }

    public IReadOnlyList<TeamMemberDto> TeamMembers { get; set; } = Array.Empty<TeamMemberDto>();

    public IReadOnlyList<RecentEmployeeDto> RecentTeamJoiners { get; set; } = Array.Empty<RecentEmployeeDto>();
}

public class TeamMemberDto
{
    public int Id { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string EmployeeName { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string DesignationTitle { get; set; } = string.Empty;

    public EmployeeStatus Status { get; set; }

    public DateTime DateOfJoining { get; set; }
}
