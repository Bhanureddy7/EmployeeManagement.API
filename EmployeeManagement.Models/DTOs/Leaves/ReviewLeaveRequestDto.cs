using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Leaves;

public class ReviewLeaveRequestDto
{
    [StringLength(500, ErrorMessage = "Reviewer comments cannot exceed 500 characters.")]
    public string? ReviewerComments { get; set; }
}
