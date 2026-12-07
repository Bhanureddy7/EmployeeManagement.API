using System.ComponentModel.DataAnnotations;

namespace EmployeeManagement.Models.DTOs.Users;

public class SetUserStatusRequestDto
{
    [Required(ErrorMessage = "IsActive is required.")]
    public bool? IsActive { get; set; }
}
