using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Attendance;

public class CheckInRequestDto
{
    [StringLength(500, ErrorMessage = "Remarks cannot exceed 500 characters.")]
    public string? Remarks { get; set; }
}
