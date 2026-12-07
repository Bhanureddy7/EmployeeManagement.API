namespace EmployeeManagement.Models.DTOs.Attendance;

public class AttendanceSummaryDto
{
    public int Total { get; set; }

    public int Present { get; set; }

    public int HalfDay { get; set; }

    public int Absent { get; set; }

    public int MarkedPresentForDate { get; set; }
}
