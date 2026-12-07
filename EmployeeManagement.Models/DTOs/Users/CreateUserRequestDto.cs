using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Users;

public class CreateUserRequestDto
{
    [Required(ErrorMessage = "Username is required.")]
    [StringLength(100, ErrorMessage = "Username cannot exceed 100 characters.")]
    public string Username { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [StringLength(256, ErrorMessage = "Email cannot exceed 256 characters.")]
    [EmailAddress(ErrorMessage = "Email format is invalid.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(128, MinimumLength = 8, ErrorMessage = "Password must be between 8 and 128 characters.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "EmployeeId is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "EmployeeId must be a valid positive ID.")]
    public int? EmployeeId { get; set; }

    [Required(ErrorMessage = "At least one role must be assigned.")]
    [MinLength(1, ErrorMessage = "At least one role must be assigned.")]
    public IReadOnlyList<int> RoleIds { get; set; } = Array.Empty<int>();

    public bool IsActive { get; set; } = true;
}
