using EmployeeManagement.Models.Enums;

namespace EmployeeManagement.Models.DTOs.Attendance;

public class AttendanceResponseDto
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public string EmployeeCode { get; set; } = string.Empty;

    public string EmployeeName { get; set; } = string.Empty;

    public string DepartmentName { get; set; } = string.Empty;

    public string DesignationTitle { get; set; } = string.Empty;

    public DateTime AttendanceDate { get; set; }

    public DateTime? CheckInAt { get; set; }

    public DateTime? CheckOutAt { get; set; }

    public int? TotalWorkingMinutes { get; set; }

    public AttendanceStatus Status { get; set; }

    public string? Remarks { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
