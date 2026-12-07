using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Designations;

public class UpdateDesignationRequestDto
{
    [Required(ErrorMessage = "Designation title is required.")]
    [StringLength(100, ErrorMessage = "Designation title cannot exceed 100 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Designation code is required.")]
    [StringLength(20, ErrorMessage = "Designation code cannot exceed 20 characters.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Level is required.")]
    [Range(1, 5, ErrorMessage = "Level must be between 1 and 5.")]
    public int? Level { get; set; }

    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "IsActive is required.")]
    public bool? IsActive { get; set; }
}
