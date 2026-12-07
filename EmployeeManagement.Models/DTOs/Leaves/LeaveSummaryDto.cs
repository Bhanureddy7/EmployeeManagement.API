namespace EmployeeManagement.Models.DTOs.Leaves;

public class LeaveSummaryDto
{
    public int Total { get; set; }

    public int Pending { get; set; }

    public int Approved { get; set; }

    public int Rejected { get; set; }

    public int Cancelled { get; set; }

    public int ActiveOnLeave { get; set; }
}
