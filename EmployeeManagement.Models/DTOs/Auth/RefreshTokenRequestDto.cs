using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Auth;

public class RefreshTokenRequestDto
{
    [Required(ErrorMessage = "Refresh token is required.")]
    public string RefreshToken { get; set; } = string.Empty;
}
