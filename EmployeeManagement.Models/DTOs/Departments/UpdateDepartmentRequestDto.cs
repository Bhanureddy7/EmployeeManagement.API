using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Departments;

public class UpdateDepartmentRequestDto
{
    [Required(ErrorMessage = "Department name is required.")]
    [StringLength(100, ErrorMessage = "Department name cannot exceed 100 characters.")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Department code is required.")]
    [StringLength(20, ErrorMessage = "Department code cannot exceed 20 characters.")]
    public string Code { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "IsActive is required.")]
    public bool? IsActive { get; set; }
}
