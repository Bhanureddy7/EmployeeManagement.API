namespace EmployeeManagement.Models.DTOs.Users;

public class AdminResetPasswordResponseDto
{
    public int UserId { get; set; }

    public string Username { get; set; } = string.Empty;

    public string TemporaryPassword { get; set; } = string.Empty;

    public bool MustChangePassword { get; set; }
}
