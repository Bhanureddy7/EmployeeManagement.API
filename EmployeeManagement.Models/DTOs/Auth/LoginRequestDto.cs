using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Auth;

public class LoginRequestDto
{
    [Required(ErrorMessage = "Username or email is required.")]
    [StringLength(256, ErrorMessage = "Username or email cannot exceed 256 characters.")]
    public string UsernameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required.")]
    public string Password { get; set; } = string.Empty;
}
