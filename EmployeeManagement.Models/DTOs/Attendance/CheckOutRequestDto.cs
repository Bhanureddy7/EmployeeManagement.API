using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Attendance;

public class CheckOutRequestDto
{
    [StringLength(500, ErrorMessage = "Remarks cannot exceed 500 characters.")]
    public string? Remarks { get; set; }
}
